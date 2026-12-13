using System.IO;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

internal static class BundledEngine
{
    private const string Resource = "Tunix.Connect.ApprovedEngine.json";
    internal static string InstalledDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "OpenConnect");
    private static string BundledDirectory => Path.Combine(AppContext.BaseDirectory, "vpn-engine");
    public static bool Available
    {
        get
        {
            using var stream = typeof(BundledEngine).Assembly.GetManifestResourceStream(Resource);
            return stream is not null;
        }
    }
    public static bool Present => File.Exists(Path.Combine(BundledDirectory, "openconnect.exe")) ||
        File.Exists(Path.Combine(InstalledDirectory, "openconnect.exe"));
    public static async Task<(string Path, string Digest)> VerifyInstalledAsync(CancellationToken token)
    {
        using var stream = typeof(BundledEngine).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidDataException("No embedded trusted engine inventory.");
        if (!Directory.Exists(InstalledDirectory)) throw new DirectoryNotFoundException("Approved engine not installed.");
        var digest = await EngineInventory.VerifyAsync(InstalledDirectory, stream, token, installedDistribution: true);
        return (Path.Combine(InstalledDirectory, "openconnect.exe"), digest);
    }
    public static async Task<(string Path, string Digest)> VerifyAsync(CancellationToken token)
    {
        using var stream = typeof(BundledEngine).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidDataException("No embedded trusted engine inventory.");
        bool bundled = Directory.Exists(BundledDirectory);
        var directory = bundled ? BundledDirectory : InstalledDirectory;
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("Approved engine not installed.");
        var digest = await EngineInventory.VerifyAsync(directory, stream, token, installedDistribution: !bundled);
        return (Path.Combine(directory, "openconnect.exe"), digest);
    }
}
