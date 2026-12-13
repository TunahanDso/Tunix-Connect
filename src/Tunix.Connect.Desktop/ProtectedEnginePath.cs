using System.Collections.Generic;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Tunix.Connect.Desktop;

// Conservative ACL gate: no standard-user write/replace rights on the upstream engine
// directory, its files or Program Files. Not a substitute for OS publisher trust.
internal static class ProtectedEnginePath
{
    private static readonly HashSet<string> Trusted = new(StringComparer.Ordinal)
    {
        "S-1-5-18", // SYSTEM
        "S-1-5-32-544", // Administrators
        "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464" // TrustedInstaller
    };
    private const FileSystemRights WriteRights = FileSystemRights.WriteData | FileSystemRights.AppendData |
        FileSystemRights.WriteAttributes | FileSystemRights.WriteExtendedAttributes |
        FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles |
        FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;

    private static void Check(FileSystemInfo item, FileSystemSecurity security)
    {
        if ((item.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new UnauthorizedAccessException("Redirected engine path.");
        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !Trusted.Contains(owner.Value))
            throw new UnauthorizedAccessException("Untrusted file owner.");
        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if ((rule.PropagationFlags & PropagationFlags.InheritOnly) != 0 ||
                rule.AccessControlType != AccessControlType.Allow) continue;
            if ((rule.FileSystemRights & WriteRights) != 0 &&
                !Trusted.Contains(rule.IdentityReference.Value))
                throw new UnauthorizedAccessException("Non-administrator write access.");
        }
    }
    public static void Verify(string executable)
    {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string directory = Path.Combine(root, "OpenConnect");
        string expected = Path.Combine(directory, "openconnect.exe");
        if (!string.Equals(Path.GetFullPath(executable), expected, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Only the protected upstream engine can be elevated.");
        foreach (var path in new[] { root, directory })
        {
            var info = new DirectoryInfo(path);
            Check(info, info.GetAccessControl());
        }
        foreach (var path in Directory.EnumerateFiles(directory))
        {
            var info = new FileInfo(path);
            Check(info, info.GetAccessControl());
        }
    }
}
