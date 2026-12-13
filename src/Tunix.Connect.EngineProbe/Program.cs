using Tunix.Connect.VpnWorker;
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: EngineProbe <trusted-staged-manifest>");
    return 2;
}
try
{
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    await InstallProbe.RunAsync(args[0], deadline.Token);
    Console.WriteLine("Installed OpenConnect inventory matches approved manifest.");
    var executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OpenConnect","openconnect.exe");
    Tunix.Connect.Desktop.ProtectedEnginePath.Verify(executable);
    Console.WriteLine("Protected engine path and ACL gate passed.");
    return 0;
}
catch (UnauthorizedAccessException ex) { Console.Error.WriteLine($"Protected installation rejected: {ex.Message}"); }
catch (DirectoryNotFoundException) { Console.Error.WriteLine("Expected Program Files/OpenConnect directory missing."); }
catch (System.Security.Cryptography.CryptographicException) { Console.Error.WriteLine("Installed file hash mismatch."); }
catch (InvalidDataException ex) { Console.Error.WriteLine(ex.Message); }
catch (OperationCanceledException) { Console.Error.WriteLine("Inventory check cancelled or timed out."); }
catch (Exception ex) { Console.Error.WriteLine($"Inventory rejected: {ex.GetType().Name}"); }
return 1;
