using System.Security.Cryptography;
using System.Runtime.Versioning;

namespace Tunix.Connect.Security;

// Primitive only. A future approved provider must explicitly request storage.
// Never call it with account credentials until the provider integration is authorized.
[SupportedOSPlatform("windows")]
public static class UserSecretProtector
{
    private static readonly byte[] Purpose = "Tunix.Connect.VpnCredential.v1"u8.ToArray();

    public static byte[] Protect(ReadOnlySpan<byte> secret)
    {
        if (secret.Length is < 1 or > 16384) throw new ArgumentOutOfRangeException(nameof(secret));
        var copy = secret.ToArray();
        try { return ProtectedData.Protect(copy, Purpose, DataProtectionScope.CurrentUser); }
        finally { CryptographicOperations.ZeroMemory(copy); }
    }

    // Caller owns the returned plaintext and must zero it after use.
    public static byte[] Unprotect(ReadOnlySpan<byte> protectedSecret)
    {
        if (protectedSecret.Length is < 1 or > 65536) throw new ArgumentOutOfRangeException(nameof(protectedSecret));
        var copy = protectedSecret.ToArray();
        try { return ProtectedData.Unprotect(copy, Purpose, DataProtectionScope.CurrentUser); }
        finally { CryptographicOperations.ZeroMemory(copy); }
    }
}
