using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

internal static class WindowsDiagnostics
{
    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetBestInterface(uint destination, out uint index);

    private static bool IsFortinet(NetworkInterface adapter) =>
        adapter.Description.Contains("Fortinet", StringComparison.OrdinalIgnoreCase) ||
        adapter.Description.Contains("FortiClient", StringComparison.OrdinalIgnoreCase);

    private static (RouteKind Route, bool? FortinetUp) ReadRoute()
    {
        try
        {
            var adapters = NetworkInterface.GetAllNetworkInterfaces();
            var up = adapters.Any(a => IsFortinet(a) && a.OperationalStatus == OperationalStatus.Up);
            uint destination = BitConverter.ToUInt32(LicenseMonitor.Address.GetAddressBytes(), 0);
            uint result = GetBestInterface(destination, out uint index);
            if (result != 0) return (result == 1231 ? RouteKind.NoRoute : RouteKind.Unknown, up);
            foreach (var a in adapters)
            {
                try
                {
                    if (a.GetIPProperties().GetIPv4Properties()?.Index != index) continue;
                    if (IsFortinet(a)) return (RouteKind.FortinetCandidate, up);
                    if (a.NetworkInterfaceType is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp ||
                        a.Description.Contains("Wintun", StringComparison.OrdinalIgnoreCase))
                        return (RouteKind.TunnelCandidate, up);
                    return (RouteKind.Other, up);
                }
                catch (NetworkInformationException) { }
            }
            return (RouteKind.Unknown, up);
        }
        catch (Exception) { return (RouteKind.Unknown, null); }
    }
    private static ConfigurationMatch ReadRegistry(RegistryView view)
    {
        try
        {
            using var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
            using var key = hive.OpenSubKey(@"SOFTWARE\FLEXlm License Manager", false);
            var value = key?.GetValue("SW_D_LICENSE_FILE", null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            return value is null or string ? ConfigurationCheck.Classify(value as string) : ConfigurationMatch.Unreadable;
        }
        catch (Exception) { return ConfigurationMatch.Unreadable; }
    }
    private static async Task<DnsStatus> CheckDnsAsync(CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(4));
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(GatewayProbe.Host, deadline.Token);
            return addresses.Length > 0 ? DnsStatus.Resolved : DnsStatus.Failed;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return DnsStatus.TimedOut; }
        catch (SocketException) { token.ThrowIfCancellationRequested(); return DnsStatus.Failed; }
    }
    public static async Task<DiagnosticSummary> CollectAsync(CancellationToken token)
    {
        var route = ReadRoute();
        var reg64 = ReadRegistry(RegistryView.Registry64);
        var reg32 = ReadRegistry(RegistryView.Registry32);
        var env = ConfigurationCheck.Classify(Environment.GetEnvironmentVariable("SW_D_LICENSE_FILE"));
        var dns = CheckDnsAsync(token);
        var gateway = new GatewayProbe().CheckAsync(token);
        var monitor = new LicenseMonitor(new TcpPortProbe(TimeSpan.FromSeconds(3)));
        async Task<List<LicenseHealth>> SampleAsync()
        {
            var samples = new List<LicenseHealth>();
            for (int i = 0; i < 3; i++)
            {
                token.ThrowIfCancellationRequested();
                samples.Add(await monitor.CheckAsync(token));
                if (i < 2) await Task.Delay(TimeSpan.FromSeconds(1), token);
            }
            return samples;
        }
        var sampling = SampleAsync();
        await Task.WhenAll(dns, gateway, sampling);
        token.ThrowIfCancellationRequested();
        return new(DateTimeOffset.UtcNow, route.Route, route.FortinetUp, await dns, reg64, reg32, env, await sampling, await gateway);
    }
}
