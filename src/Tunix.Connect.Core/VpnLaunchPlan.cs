using System.Diagnostics;
using System.Security.Cryptography;

namespace Tunix.Connect.Core;

// Lab only: no credentials accepted, no insecure TLS switches, no client impersonation.
public static class VpnLaunchPlan
{
    public const int ReconnectTimeoutSeconds = 120;
    public static async Task<ProcessStartInfo> CreateAsync(
        string executable, string trustedSha256, bool universityAuthorized, CancellationToken token)
    {
        if (!universityAuthorized) throw new InvalidOperationException("University authorization required.");
        if (!Path.IsPathFullyQualified(executable) ||
            !string.Equals(Path.GetFileName(executable), "openconnect.exe", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("An absolute OpenConnect executable path is required.");
        if (trustedSha256.Length != 64 || !trustedSha256.All(Uri.IsHexDigit))
            throw new ArgumentException("A trusted SHA-256 digest is required.");
        await using var stream = File.OpenRead(executable);
        var actual = Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
        token.ThrowIfCancellationRequested();
        if (!string.Equals(actual, trustedSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Executable digest mismatch.");
        var plan = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            RedirectStandardInput = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false
        };
        plan.ArgumentList.Add("--protocol=fortinet");
        // Only the existing authenticated session may recover, subject to server policy.
        plan.ArgumentList.Add($"--reconnect-timeout={ReconnectTimeoutSeconds}");
        plan.ArgumentList.Add("https://vpn.yildiz.edu.tr:443/");
        return plan;
    }
}
