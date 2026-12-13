using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace Tunix.Connect.Core;

public enum Reachability { Unknown, Reachable, TimedOut, Failed }
public sealed record PortResult(int Port, Reachability State, TimeSpan Elapsed);
public sealed record LicenseHealth(DateTimeOffset CheckedAt, PortResult Manager, PortResult Vendor)
{
    public bool NetworkReady => Manager.State == Reachability.Reachable && Vendor.State == Reachability.Reachable;
}
public interface IPortProbe
{
    Task<PortResult> CheckAsync(IPAddress address, int port, CancellationToken cancellationToken);
}
public sealed class TcpPortProbe(TimeSpan timeout) : IPortProbe
{
    public async Task<PortResult> CheckAsync(IPAddress address, int port, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var timer = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        using var client = new TcpClient(address.AddressFamily);
        try
        {
            await client.ConnectAsync(address, port, deadline.Token).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return new(port, Reachability.Reachable, timer.Elapsed);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(port, Reachability.TimedOut, timer.Elapsed);
        }
        catch (SocketException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return new(port, Reachability.Failed, timer.Elapsed);
        }
    }
}
public sealed class LicenseMonitor(IPortProbe probe)
{
    public static IPAddress Address { get; } = IPAddress.Parse("10.250.255.10");
    public async Task<LicenseHealth> CheckAsync(CancellationToken token)
    {
        var manager = probe.CheckAsync(Address, 25734, token);
        var vendor = probe.CheckAsync(Address, 25735, token);
        await Task.WhenAll(manager, vendor).ConfigureAwait(false);
        return new(DateTimeOffset.UtcNow, await manager, await vendor);
    }
}

// Bounded failure classification; no automatic credential retries.
public sealed class ConnectionState
{
    public int ConsecutiveFailures { get; private set; }
    public bool SaveWarning => ConsecutiveFailures >= 2;
    public void Observe(LicenseHealth health)
    {
        ConsecutiveFailures = health.NetworkReady ? 0 : Math.Min(ConsecutiveFailures + 1, 3);
    }
}
