using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security;

namespace Tunix.Connect.Security;

// Generic Credential Manager entry, scoped to the current Windows account.
// No password strings, command-line secrets, clipboard, or export capability.
// Development primitive: live use belongs to the separately reviewed Worker.
[SupportedOSPlatform("windows")]
public sealed class VpnCredentialVault
{
    public const string UniversityTarget = "Tunix.Connect/YTU/vpn.yildiz.edu.tr:443/v1";
    private const uint Generic = 1, PersistLocalMachine = 2;
    private const int NotFound = 1168;
    private readonly string target;

    public VpnCredentialVault() : this(UniversityTarget) { }
    // Isolate synthetic tests from the real entry.
    private VpnCredentialVault(string targetName) => target = targetName;
    public static VpnCredentialVault CreateTestVault(Guid id) =>
        new("Tunix.Connect.Tests/" + id.ToString("N"));

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeCredential
    {
        public uint Flags, Type;
        public IntPtr TargetName, Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist, AttributeCount;
        public IntPtr Attributes, TargetAlias, UserName;
    }
    [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true, ExactSpelling=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredWriteW(ref NativeCredential credential, uint flags);
    [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true, ExactSpelling=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredReadW(string target, uint type, uint flags, out IntPtr credential);
    [DllImport("advapi32.dll", CharSet=CharSet.Unicode, SetLastError=true, ExactSpelling=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredDeleteW(string target, uint type, uint flags);
    [DllImport("advapi32.dll", ExactSpelling=true)]
    private static extern void CredFree(IntPtr buffer);

    private static bool ValidAccount(string? account) =>
        account is { Length: > 0 and <= 64 } &&
        account.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');
    private static bool ValidCharacter(char c) => c is not ('\0' or '\r' or '\n');

    public void Save(string account, SecureString password)
    {
        if (!ValidAccount(account)) throw new ArgumentException("Invalid account identifier.");
        ArgumentNullException.ThrowIfNull(password);
        if (password.Length is < 1 or > 1024) throw new ArgumentException("Invalid password length.");
        IntPtr secret = IntPtr.Zero, name = IntPtr.Zero, user = IntPtr.Zero;
        try
        {
            secret = Marshal.SecureStringToGlobalAllocUnicode(password);
            for (int i=0; i<password.Length; i++)
                if (!ValidCharacter((char)Marshal.ReadInt16(secret,i*2)))
                    throw new ArgumentException("Unsupported password character.");
            name = Marshal.StringToHGlobalUni(target);
            user = Marshal.StringToHGlobalUni(account);
            var item = new NativeCredential
            {
                Type=Generic, TargetName=name, UserName=user, Persist=PersistLocalMachine,
                CredentialBlobSize=checked((uint)password.Length*2), CredentialBlob=secret
            };
            if (!CredWriteW(ref item,0)) throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        finally
        {
            if (secret!=IntPtr.Zero) Marshal.ZeroFreeGlobalAllocUnicode(secret);
            if (name!=IntPtr.Zero) Marshal.FreeHGlobal(name);
            if (user!=IntPtr.Zero) Marshal.FreeHGlobal(user);
        }
    }

    // Caller owns the returned SecureString and must dispose it immediately after use.
    // Do not return a credential belonging to a different account.
    public SecureString? Read(string account)
    {
        if (!ValidAccount(account)) throw new ArgumentException("Invalid account identifier.");
        if (!CredReadW(target,Generic,0,out var pointer))
        {
            int error=Marshal.GetLastWin32Error();
            if (error==NotFound) return null;
            throw new Win32Exception(error);
        }
        try
        {
            var item=Marshal.PtrToStructure<NativeCredential>(pointer);
            if (item.Type!=Generic || item.CredentialBlob==IntPtr.Zero ||
                item.CredentialBlobSize is < 2 or > 2048 || item.CredentialBlobSize%2!=0)
                throw new InvalidDataException("Invalid vault entry.");
            if (!string.Equals(Marshal.PtrToStringUni(item.UserName),account,StringComparison.Ordinal))
                return null;
            var result=new SecureString();
            try
            {
                for (int i=0; i<(int)item.CredentialBlobSize; i+=2)
                {
                    char c=(char)Marshal.ReadInt16(item.CredentialBlob,i);
                    if (!ValidCharacter(c)) throw new InvalidDataException("Invalid vault entry.");
                    result.AppendChar(c);
                }
                result.MakeReadOnly();
                return result;
            }
            catch { result.Dispose(); throw; }
        }
        finally { CredFree(pointer); }
    }

    public void Forget()
    {
        if (!CredDeleteW(target,Generic,0))
        {
            int error=Marshal.GetLastWin32Error();
            if (error!=NotFound) throw new Win32Exception(error);
        }
    }
}
