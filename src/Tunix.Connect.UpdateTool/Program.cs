using System.Security.Cryptography;
using Tunix.Connect.Core;

if (args.Length != 5 || !Version.TryParse(args[0], out var installed))
{
    Console.Error.WriteLine("Usage: UpdateTool <installed-version> <trusted-public-key.pem> <manifest.json> <manifest.sig> <setup.exe>");
    return 2;
}
try
{
    static byte[] ReadBounded(string path, int max)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length < 1 || stream.Length > max) throw new InvalidDataException("File size rejected.");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }
    using var rsa = RSA.Create();
    rsa.ImportFromPem(System.Text.Encoding.UTF8.GetString(ReadBounded(args[1], 8192)));
    var manifest = UpdateVerifier.VerifyManifest(ReadBounded(args[2], 16384), ReadBounded(args[3], 1024), rsa, installed);
    if (!string.Equals(Path.GetFileName(args[4]), manifest.FileName, StringComparison.Ordinal))
        throw new InvalidDataException("Unexpected file name.");
    using var package = new FileStream(args[4], FileMode.Open, FileAccess.Read, FileShare.Read);
    await UpdateVerifier.VerifyPackageAsync(manifest, package, CancellationToken.None);
    Console.WriteLine("Manifest signature and package digest verified against supplied trusted key.");
    Console.WriteLine("No installer executed. Check Authenticode publisher before manual installation.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Verification rejected: {ex.GetType().Name}");
    return 1;
}
