using System.Security.Cryptography;
using System.Text.Json;

namespace Tunix.Connect.Core;

public sealed record EngineManifest(string Version, Dictionary<string,string> Files);
public static class EngineInventory
{
    public static async Task<string> VerifyAsync(string directory, Stream trustedManifest, CancellationToken token, bool installedDistribution = false)
    {
        var manifest = await JsonSerializer.DeserializeAsync<EngineManifest>(trustedManifest, cancellationToken: token).ConfigureAwait(false)
            ?? throw new InvalidDataException("Missing engine manifest.");
        if (manifest.Version != "9.21" || manifest.Files is null || manifest.Files.Count is < 4 or > 200)
            throw new InvalidDataException("Unapproved engine manifest.");
        var expected = new Dictionary<string,string>(manifest.Files, StringComparer.OrdinalIgnoreCase);
        foreach (var required in new[] {"openconnect.exe","wintun.dll","vpnc-script-win.js","list-system-keys.exe"})
            if (!expected.ContainsKey(required)) throw new InvalidDataException("Required engine file absent.");
        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0 ||
            Directory.EnumerateDirectories(directory).Any())
            throw new InvalidDataException("Unexpected engine directory.");
        var actual = Directory.EnumerateFiles(directory).ToArray();
        if (!installedDistribution && actual.Length != expected.Count) throw new InvalidDataException("Unexpected engine payload.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in actual)
        {
            token.ThrowIfCancellationRequested();
            var name = Path.GetFileName(path);
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Reparse point in engine payload.");
            // Only these observed installer-created ancillary files are excluded from the manifest.
            // Neither is executed or opened by Tunix.
            if (installedDistribution && !expected.ContainsKey(name) &&
                (string.Equals(name, "Uninstall OpenConnect.exe", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(name, "Online Documentation.url", StringComparison.OrdinalIgnoreCase))) continue;
            if (!seen.Add(name) || !expected.TryGetValue(name, out var digest) || digest is null || digest.Length != 64 ||
                !digest.All(Uri.IsHexDigit))
                throw new InvalidDataException("Unexpected engine file.");
            await using var stream = File.OpenRead(path);
            var hash = await SHA256.HashDataAsync(stream, token).ConfigureAwait(false);
            if (!CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(digest)))
                throw new CryptographicException("Engine file changed.");
        }
        if (seen.Count != expected.Count) throw new InvalidDataException("Installed engine files missing.");
        return expected["openconnect.exe"];
    }
}
