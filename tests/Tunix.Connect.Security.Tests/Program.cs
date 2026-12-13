using System.Security.Cryptography;
using Tunix.Connect.Security;

if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
var sample = RandomNumberGenerator.GetBytes(32);
byte[]? roundTrip = null;
try
{
    var encrypted = UserSecretProtector.Protect(sample);
    if (encrypted.SequenceEqual(sample)) throw new Exception("Plaintext returned");
    roundTrip = UserSecretProtector.Unprotect(encrypted);
    if (!CryptographicOperations.FixedTimeEquals(sample, roundTrip)) throw new Exception("DPAPI round trip failed");
    encrypted[encrypted.Length / 2] ^= 1;
    try
    {
        var unexpected = UserSecretProtector.Unprotect(encrypted);
        CryptographicOperations.ZeroMemory(unexpected);
        throw new Exception("Modified ciphertext accepted");
    }
    catch (CryptographicException) { }
    Console.WriteLine("DPAPI checks passed using random test data only.");
}
finally
{
    CryptographicOperations.ZeroMemory(sample);
    if (roundTrip is not null) CryptographicOperations.ZeroMemory(roundTrip);
}
