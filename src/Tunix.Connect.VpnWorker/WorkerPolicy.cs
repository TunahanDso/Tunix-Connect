using System.IO;
using System.Security.Principal;
using Tunix.Connect.Core;

namespace Tunix.Connect.VpnWorker;

// A source-only development worker is never eligible to open a live tunnel.
// Enabling release requires a separate security-reviewed signed installation,
// including protected runtime/loader, executable and dependency verification.
internal static class WorkerPolicy
{
    public static bool ReleaseEnabled => false;
    public static bool Elevated
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    private static string ProgramFiles => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
    private static string WorkerDirectory => Path.Combine(ProgramFiles, "Tunix Connect", "Worker");
    private static string EngineDirectory => Path.Combine(ProgramFiles, "OpenConnect");

    public static async Task<(string Path, string Digest)> VerifyAsync(CancellationToken token)
    {
        if (!ReleaseEnabled)
            throw new InvalidOperationException("Release signing and privilege review pending.");
        if (!Elevated) throw new UnauthorizedAccessException("Worker requires an approved elevated installation.");
        if (!string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory)),
                           WorkerDirectory, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Unexpected worker installation.");
        foreach (var path in new[] {ProgramFiles, Path.GetDirectoryName(WorkerDirectory)!, WorkerDirectory, EngineDirectory})
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new UnauthorizedAccessException("Unexpected redirect in protected path.");
        using var manifest = typeof(WorkerPolicy).Assembly.GetManifestResourceStream("Tunix.Connect.Worker.EngineManifest.json")
            ?? throw new InvalidDataException("Missing approved engine inventory.");
        var digest = await EngineInventory.VerifyAsync(EngineDirectory, manifest, token, installedDistribution: true);
        return (Path.Combine(EngineDirectory, "openconnect.exe"), digest);
    }
}
