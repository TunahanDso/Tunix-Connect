using System.Diagnostics;
using System.Security.Cryptography;

namespace Tunix.Connect.Core;

// Fixed authorized endpoint; no insecure TLS switches or client impersonation.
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

    // Live-tested YTU profile. UAC elevates only the protected, verified upstream engine.
    // No password/cookie arguments, redirects, shell script or certificate overrides.
    // Optional user identifier is process metadata; it is never a password.
    public static bool IsRememberableUsername(string? value) => value is { Length: > 0 and <= 64 } &&
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');
    public static async Task<ProcessStartInfo> CreateElevatedInteractiveAsync(string executable,
        string trustedSha256, bool universityAuthorized, CancellationToken token, string? username = null)
    {
        if (username is not null && !IsRememberableUsername(username)) throw new ArgumentException("Invalid account identifier.");
        var plan = await CreateAsync(executable, trustedSha256, universityAuthorized, token).ConfigureAwait(false);
        plan.ArgumentList.Clear();
        plan.ArgumentList.Add("--protocol=fortinet");
        plan.ArgumentList.Add("--no-dtls");
        if (username is not null) plan.ArgumentList.Add("--user=" + username);
        plan.ArgumentList.Add("https://vpn.yildiz.edu.tr:443/");
        plan.UseShellExecute = true;
        plan.Verb = "runas";
        plan.WindowStyle = ProcessWindowStyle.Normal;
        return plan;
    }

    // Restricted Worker profile: match the observed working HTTPS-only university
    // connection. Never initiate a fresh login automatically after disconnection.
    public static async Task<ProcessStartInfo> CreateWorkerAsync(string executable, string trustedSha256,
        bool universityAuthorized, string username, CancellationToken token)
    {
        if (!IsRememberableUsername(username)) throw new ArgumentException("Invalid account identifier.");
        var plan = await CreateDesktopAsync(executable, trustedSha256, universityAuthorized, username, token);
        plan.ArgumentList.Remove($"--reconnect-timeout={ReconnectTimeoutSeconds}");
        plan.ArgumentList.Insert(plan.ArgumentList.Count - 1, "--no-dtls");
        // Do not inherit user-controlled OpenConnect configuration via its working
        // directory. Broader native loader/environment review is still a release gate.
        return plan;
    }

    // Basic password flow only. Additional interactive forms must fail closed.
    public static async Task<ProcessStartInfo> CreateDesktopAsync(string executable, string trustedSha256,
        bool universityAuthorized, string username, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length > 256 || username.Any(char.IsControl))
            throw new ArgumentException("Invalid account name.");
        var plan = await CreateAsync(executable, trustedSha256, universityAuthorized, token);
        plan.ArgumentList.Insert(0, "--non-inter");
        plan.ArgumentList.Insert(1, "--passwd-on-stdin");
        plan.ArgumentList.Insert(2, "--user=" + username);
        plan.RedirectStandardInput = true;
        plan.RedirectStandardOutput = true;
        plan.RedirectStandardError = true;
        plan.StandardInputEncoding = new System.Text.UTF8Encoding(false);
        // Retain an actual console for the Windows routing script and graceful stop.
        // The desktop does not display or retain raw provider output.
        plan.CreateNoWindow = false;
        plan.WindowStyle = ProcessWindowStyle.Hidden;
        return plan;
    }
}
