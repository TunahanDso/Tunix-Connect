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

 // No actual university credentials. Unique, temporary Credential Manager test target.
var vault = VpnCredentialVault.CreateTestVault(Guid.NewGuid());
using var synthetic = new System.Security.SecureString();
var random = RandomNumberGenerator.GetBytes(24);
try
{
    foreach (byte b in random) synthetic.AppendChar((char)('A'+b%26));
    synthetic.MakeReadOnly();
    vault.Forget();
    using (var absent = vault.Read("test-account"))
        if (absent is not null) throw new Exception("Unexpected vault entry");
    vault.Save("test-account", synthetic);
    using (var wrong = vault.Read("other-account"))
        if (wrong is not null) throw new Exception("Account mismatch returned a secret");
    using (var restored = vault.Read("test-account"))
    {
        if (restored is null || restored.Length != synthetic.Length) throw new Exception("Vault round trip failed");
        IntPtr memory=IntPtr.Zero;
        try
        {
            memory=System.Runtime.InteropServices.Marshal.SecureStringToGlobalAllocUnicode(restored);
            for(int i=0;i<random.Length;i++)
                if(System.Runtime.InteropServices.Marshal.ReadInt16(memory,i*2) != 'A'+random[i]%26)
                    throw new Exception("Vault content mismatch");
        }
        finally { if(memory!=IntPtr.Zero) System.Runtime.InteropServices.Marshal.ZeroFreeGlobalAllocUnicode(memory); }
    }
    vault.Forget();
    using (var deleted = vault.Read("test-account"))
        if (deleted is not null) throw new Exception("Vault forget failed");
    bool invalid=false;
    try { vault.Save("invalid account",synthetic); }
    catch(ArgumentException) { invalid=true; }
    if(!invalid) throw new Exception("Invalid identifier accepted");
    Console.WriteLine("Credential Manager synthetic round-trip, account binding and deletion checks passed.");
}
finally
{
    CryptographicOperations.ZeroMemory(random);
    vault.Forget();
}
