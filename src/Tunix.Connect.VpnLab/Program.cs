using System.Diagnostics;
using Tunix.Connect.Core;

if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("Windows lab only.");
    return 2;
}
if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: VpnLab <absolute-openconnect.exe-path> <trusted-SHA256>");
    return 2;
}
Console.WriteLine("Experimental interoperability lab. Not an official YTU client.");
Console.WriteLine("Verify the full distribution (including scripts and DLLs) from a trusted source.");
Console.WriteLine("Do not run alongside another VPN. Use a dedicated test machine.");
Console.WriteLine("Never accept an invalid certificate or bypass MFA. Stop if authentication fails.");
Console.WriteLine("Only OpenConnect may recover its existing authenticated session (120-second limit, subject to YTU policy).");
Console.WriteLine("Tunix will not restart the VPN process or supply credentials after it exits.");
Console.Write("Has YTU explicitly authorized this test? Type AUTHORIZED to proceed: ");
if (!string.Equals(Console.ReadLine(), "AUTHORIZED", StringComparison.Ordinal)) return 2;
try
{
    var plan = await VpnLaunchPlan.CreateAsync(args[0], args[1], true, CancellationToken.None);
    // Foreground interactive authentication: credentials stay with OpenConnect.
    // No unattended authentication, no forced termination, no route modifications here.
    using var process = Process.Start(plan) ?? throw new InvalidOperationException("Unable to start OpenConnect.");
    await process.WaitForExitAsync();
    Console.WriteLine($"OpenConnect exited ({process.ExitCode}). No automatic process restart. Verify route and DNS restoration.");
    return process.ExitCode;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Lab stopped: {ex.GetType().Name}. Check trusted installation and permissions.");
    return 1;
}
