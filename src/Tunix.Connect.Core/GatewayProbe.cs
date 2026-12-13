using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace Tunix.Connect.Core;

public sealed class GatewayProbe
{
    public const string Host = "vpn.yildiz.edu.tr";
    public const int Port = 443;
    public async Task<PortResult> CheckAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var clock = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(4));
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(Host, Port, deadline.Token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return new(Port, Reachability.Reachable, clock.Elapsed);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        { return new(Port, Reachability.TimedOut, clock.Elapsed); }
        catch (SocketException)
        { token.ThrowIfCancellationRequested(); return new(Port, Reachability.Failed, clock.Elapsed); }
    }
}
