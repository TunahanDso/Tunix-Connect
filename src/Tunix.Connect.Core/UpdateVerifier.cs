using System.Security.Cryptography;
using System.Text.Json;

namespace Tunix.Connect.Core;

// Verify an independently provisioned publisher key, not a key supplied by the update.
public sealed record UpdateManifest(string Version, string FileName, long Length, string Sha256);
public static class UpdateVerifier
{
    public const long MaxPackageBytes = 512L * 1024 * 1024;
    public static UpdateManifest VerifyManifest(ReadOnlySpan<byte> json, ReadOnlySpan<byte> signature,
        RSA trustedPublisher, Version installed)
    {
        if (json.Length is < 1 or > 16384 || signature.Length is < 1 or > 1024 || trustedPublisher.KeySize < 3072)
            throw new InvalidDataException("Manifest, signature or publisher key outside accepted limits.");
        if (!trustedPublisher.VerifyData(json, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
            throw new CryptographicException("Publisher signature invalid.");
        var manifest = JsonSerializer.Deserialize<UpdateManifest>(json) ?? throw new InvalidDataException("Missing manifest.");
        if (!Version.TryParse(manifest.Version, out var version) || version.Build < 0 || version.Revision != -1 ||
            version.ToString(3) != manifest.Version || version <= installed)
            throw new InvalidDataException("Update version invalid or not newer.");
        if (manifest.FileName != $"Tunix-Connect-{manifest.Version}-win-x64-setup.exe" ||
            manifest.Length is < 1 or > MaxPackageBytes ||
            manifest.Sha256 is null || manifest.Sha256.Length != 64 || !manifest.Sha256.All(Uri.IsHexDigit))
            throw new InvalidDataException("Unexpected package metadata.");
        return manifest;
    }
    public static async Task VerifyPackageAsync(UpdateManifest manifest, Stream package, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!package.CanRead || !package.CanSeek || package.Position != 0 || package.Length != manifest.Length ||
            manifest.Length is < 1 or > MaxPackageBytes)
            throw new InvalidDataException("Package length mismatch.");
        if (manifest.Sha256 is null || manifest.Sha256.Length != 64 || !manifest.Sha256.All(Uri.IsHexDigit))
            throw new InvalidDataException("Package digest metadata invalid.");
        var digest = await SHA256.HashDataAsync(package, token);
        token.ThrowIfCancellationRequested();
        if (package.Length != manifest.Length || package.Position != manifest.Length)
            throw new InvalidDataException("Package changed during verification.");
        if (!CryptographicOperations.FixedTimeEquals(digest, Convert.FromHexString(manifest.Sha256)))
            throw new CryptographicException("Package digest mismatch.");
    }
}
