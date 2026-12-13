using System.IO;
using Tunix.Connect.Core;

namespace Tunix.Connect.VpnWorker;
// Offline diagnostic only; never executes a provider or initiates a network session.
// The console probe links this source; the Worker GUI does not invoke it.
internal static class InstallProbe
{
    public static async Task RunAsync(string manifestPath, CancellationToken token)
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "OpenConnect");
        using var manifest = File.OpenRead(manifestPath);
        await EngineInventory.VerifyAsync(directory, manifest, token, installedDistribution: true).ConfigureAwait(false);
    }
}
