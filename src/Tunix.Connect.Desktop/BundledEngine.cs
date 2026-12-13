using System.IO;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

internal static class BundledEngine
{
    private const string Resource = "Tunix.Connect.ApprovedEngine.json";
    public static bool Available
    {
        get
        {
            using var stream = typeof(BundledEngine).Assembly.GetManifestResourceStream(Resource);
            return stream is not null;
        }
    }
    public static async Task<(string Path, string Digest)> VerifyAsync(CancellationToken token)
    {
        using var stream = typeof(BundledEngine).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidDataException("No embedded trusted engine inventory.");
        var directory = Path.Combine(AppContext.BaseDirectory, "vpn-engine");
        var digest = await EngineInventory.VerifyAsync(directory, stream, token);
        return (Path.Combine(directory, "openconnect.exe"), digest);
    }
}
