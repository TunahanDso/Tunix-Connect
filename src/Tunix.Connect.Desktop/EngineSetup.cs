using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;

namespace Tunix.Connect.Desktop;

// Explicit user-initiated upstream install, never silent and never auto-elevate Tunix.
internal static class EngineSetup
{
    private const string Url = "https://gitlab.com/openconnect/openconnect/-/jobs/artifacts/v9.21/raw/openconnect-installer-MinGW64-GnuTLS.exe?job=MinGW64/GnuTLS";
    private const string Digest = "6ee9e8eb9bc59ef70bb0717df7f99703f8a2ccd11d8e45d58a61f9a2e6ef7d00";
    private const long MaxBytes = 128L * 1024 * 1024;

    public static async Task<int> InstallAsync(Func<bool> confirm, CancellationToken token)
    {
        var folder = Path.Combine(Path.GetTempPath(), "Tunix-OpenConnect-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "OpenConnect-9.21-win-x64.exe");
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
            using var response = await client.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            if (response.RequestMessage?.RequestUri?.Scheme != Uri.UriSchemeHttps ||
                response.Content.Headers.ContentLength is > MaxBytes)
                throw new InvalidDataException("Unexpected upstream response.");
            await using (var input = await response.Content.ReadAsStreamAsync(token))
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[65536];
                long total = 0;
                while (true)
                {
                    int count = await input.ReadAsync(buffer.AsMemory(), token);
                    if (count == 0) break;
                    total += count;
                    if (total > MaxBytes) throw new InvalidDataException("Upstream download too large.");
                    await output.WriteAsync(buffer.AsMemory(0,count), token);
                }
            }
            // Keep a read-only file handle open through launch to prevent ordinary overwrite/deletion.
            await using var verified = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var actual = await SHA256.HashDataAsync(verified, token);
            if (!CryptographicOperations.FixedTimeEquals(actual, Convert.FromHexString(Digest)))
                throw new CryptographicException("Upstream installer checksum mismatch.");
            token.ThrowIfCancellationRequested();
            if (!confirm()) return 1223;
            token.ThrowIfCancellationRequested();
            // Normal upstream installer UI and Windows UAC; no silent arguments, no bypass.
            using var process = Process.Start(new ProcessStartInfo(path)
            { UseShellExecute = true, WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.System) })
                ?? throw new InvalidOperationException("Installer did not start.");
            await process.WaitForExitAsync();
            return process.ExitCode;
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
