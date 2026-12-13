using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

// The provider process owns the adapter, route scripts, TLS and authenticated session.
// Never infer authenticated tunnel state from a process ID or TCP reachability alone.
internal sealed class IndependentVpnSession
{
    private Process? process;
    private bool starting;
    public bool Busy => starting || process is not null;
    public bool Running => process is { HasExited: false };

    public async Task<int> RunAsync(string executable, string digest, bool authorized,
        string username, SecureString password, Action launched, CancellationToken token, bool workerProfile = false)
    {
        if (Busy) throw new InvalidOperationException("Session already active.");
        if (password.Length is < 1 or > 1024) throw new ArgumentException("Invalid password.");
        starting = true;
        Process? child = null;
        IntPtr memory = IntPtr.Zero;
        char[]? chars = null;
        try
        {
            var plan = workerProfile
                ? await VpnLaunchPlan.CreateWorkerAsync(executable, digest, authorized, username, token)
                : await VpnLaunchPlan.CreateDesktopAsync(executable, digest, authorized, username, token);
            token.ThrowIfCancellationRequested();
            // Copy only into a short-lived mutable buffer. No password in arguments, environment or storage.
            memory = Marshal.SecureStringToGlobalAllocUnicode(password);
            chars = new char[password.Length];
            Marshal.Copy(memory, chars, 0, chars.Length);
            foreach (char c in chars)
                if (c is '\r' or '\n' or '\0') throw new ArgumentException("Invalid password characters.");
            Marshal.ZeroFreeGlobalAllocUnicode(memory);
            memory = IntPtr.Zero;
            child = Process.Start(plan) ?? throw new InvalidOperationException("Provider not started.");
            process = child;
            starting = false;
            // Drain streams without storing, rendering or uploading provider messages (may contain secrets).
            Task output = DrainAsync(child.StandardOutput);
            Task error = DrainAsync(child.StandardError);
            try
            {
                launched();
                // No automatic credential retry. Closing stdin ends this one basic authentication attempt.
                await child.StandardInput.WriteAsync(chars.AsMemory(), token);
                await child.StandardInput.WriteLineAsync();
                await child.StandardInput.FlushAsync(token);
                child.StandardInput.Close();
            }
            catch
            {
                // Do not kill a potentially configured tunnel. Request normal cancellation, then observe exit.
                try { child.StandardInput.Close(); } catch (Exception) { }
                ProviderConsole.TrySignal(child.Id, true);
            }
            finally { Array.Clear(chars); password.Dispose(); }
            await child.WaitForExitAsync();
            await Task.WhenAll(output, error);
            return child.ExitCode;
        }
        finally
        {
            if (memory != IntPtr.Zero) Marshal.ZeroFreeGlobalAllocUnicode(memory);
            if (chars is not null) Array.Clear(chars);
            process = null;
            starting = false;
            child?.Dispose();
        }
    }
    private static async Task DrainAsync(StreamReader reader)
    {
        var buffer = new char[2048];
        try { while (await reader.ReadAsync(buffer.AsMemory()) != 0) Array.Clear(buffer); }
        catch (IOException) { }
        finally { Array.Clear(buffer); }
    }
    public bool RequestStop() => Running && ProviderConsole.TrySignal(process!.Id, true);
    public bool ShowConsole() => Running && ProviderConsole.TrySignal(process!.Id, false, true);
}
