using System.Net;
using System.Net.Sockets;
using Tunix.Connect.Core;

static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
var monitor = new LicenseMonitor(new FakeProbe());
var good = await monitor.CheckAsync(CancellationToken.None);
Require(good.NetworkReady, "Both ports must succeed");
var bad = good with { Vendor = new(25735, Reachability.Failed, TimeSpan.Zero) };
Require(!bad.NetworkReady, "One failed port must not be ready");
var state = new ConnectionState();
state.Observe(bad); Require(!state.SaveWarning, "Debounce first failure");
state.Observe(bad); Require(state.SaveWarning, "Warn after two failures");
state.Observe(good); Require(!state.SaveWarning, "Recovery clears warning");
using var listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
var port = ((IPEndPoint)listener.LocalEndpoint).Port;
var probe = new TcpPortProbe(TimeSpan.FromSeconds(2));
Require((await probe.CheckAsync(IPAddress.Loopback, port, CancellationToken.None)).State == Reachability.Reachable, "Real loopback TCP");
using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
try { await probe.CheckAsync(IPAddress.Loopback, port, cancelled.Token); throw new Exception("Cancellation ignored"); }
catch (OperationCanceledException) { }
Console.WriteLine("All foundation checks passed.");
sealed class FakeProbe : IPortProbe
{
    public Task<PortResult> CheckAsync(IPAddress address, int port, CancellationToken cancellationToken) => Task.FromResult(new PortResult(port, Reachability.Reachable, TimeSpan.Zero));
}
