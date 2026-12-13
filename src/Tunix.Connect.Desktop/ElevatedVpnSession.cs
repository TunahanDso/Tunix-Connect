using System.Diagnostics;
using System.IO;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

// ShellExecute/UAC opens the verified upstream console. Credentials stay in that
// console. The unelevated GUI never injects input or forcibly terminates a tunnel.
internal sealed class ElevatedVpnSession
{
    private Process? process;
    private bool starting;
    public bool Busy => starting || process is not null;
    public bool Running
    {
        get
        {
            try { return process is not null && !process.HasExited; }
            catch (Exception) { return false; }
        }
    }
    public static bool OtherEngineRunning()
    {
        var processes = Process.GetProcessesByName("openconnect");
        try { return processes.Length != 0; }
        finally { foreach (var p in processes) p.Dispose(); }
    }
    public async Task<int?> RunAsync(bool authorized, Action launched, CancellationToken token, string? username = null)
    {
        if (Busy) throw new InvalidOperationException("VPN already active.");
        if (!authorized) throw new UnauthorizedAccessException("University authorization required.");
        if (OtherEngineRunning()) throw new InvalidOperationException("Another OpenConnect session is running.");
        starting = true;
        try
        {
            var engine = await BundledEngine.VerifyInstalledAsync(token);
            ProtectedEnginePath.Verify(engine.Path);
            var plan = await VpnLaunchPlan.CreateElevatedInteractiveAsync(engine.Path, engine.Digest, authorized, token, username);
            ProtectedEnginePath.Verify(engine.Path);
            token.ThrowIfCancellationRequested();
            if (OtherEngineRunning()) throw new InvalidOperationException("Another OpenConnect session is running.");
            process = Process.Start(plan) ?? throw new InvalidOperationException("Provider did not start.");
            starting = false;
            launched();
            // The process handle may be restricted across UAC. Observe when supported;
            // never substitute an administrative Kill() or claim disconnected on failure.
            try { await process.WaitForExitAsync(); return process.ExitCode; }
            catch (Exception) when (Running || OtherEngineRunning())
            {
                while (OtherEngineRunning()) await Task.Delay(1000);
                return null;
            }
        }
        finally { process?.Dispose(); process = null; starting = false; }
    }
}
