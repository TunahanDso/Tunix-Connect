using System.IO;
using Tunix.Connect.Core;

namespace Tunix.Connect.VpnWorker;
// Offline installation validation, no process launch or authentication.
internal static class InstallProbe
{
    public static async Task RunAsync(string manifestPath)
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "OpenConnect");
        using var manifest = File.OpenRead(manifestPath);
        await EngineInventory.VerifyAsync(directory, manifest, CancellationToken.None, installedDistribution: true);
    }
}
