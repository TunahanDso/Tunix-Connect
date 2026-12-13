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
Require(RecoveryAdvisor.Evaluate(good, null).Diagnosis == ConnectionDiagnosis.Ready, "Ready independent of gateway");
Require(RecoveryAdvisor.Evaluate(bad, null).Diagnosis == ConnectionDiagnosis.PartialLicensePath, "Partial port failure");
var bothBad = bad with { Manager = new(25734, Reachability.Failed, TimeSpan.Zero) };
var gatewayUp = new PortResult(443, Reachability.Reachable, TimeSpan.Zero);
var gatewayDown = new PortResult(443, Reachability.TimedOut, TimeSpan.Zero);
Require(RecoveryAdvisor.Evaluate(bothBad, gatewayUp).Diagnosis == ConnectionDiagnosis.LicensePathUnavailable, "Gateway reachable but license path unavailable");
Require(RecoveryAdvisor.Evaluate(bothBad, gatewayDown).Diagnosis == ConnectionDiagnosis.GatewayUnreachable, "Gateway unavailable");
Require(RecoveryAdvisor.Evaluate(bothBad, null).Diagnosis == ConnectionDiagnosis.Unknown, "No gateway evidence");
var temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
try
{
    var executable = Path.Combine(temp, "openconnect.exe");
    await File.WriteAllTextAsync(executable, "test fixture, never executed");
    var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(executable)));
    bool authorizationRejected = false;
    try { await VpnLaunchPlan.CreateAsync(executable, digest, false, CancellationToken.None); }
    catch (InvalidOperationException) { authorizationRejected = true; }
    Require(authorizationRejected, "Missing authorization gate");
    bool digestRejected = false;
    try { await VpnLaunchPlan.CreateAsync(executable, new string('0', 64), true, CancellationToken.None); }
    catch (InvalidOperationException) { digestRejected = true; }
    Require(digestRejected, "Missing digest gate");
    var plan = await VpnLaunchPlan.CreateAsync(executable, digest, true, CancellationToken.None);
    Require(plan.ArgumentList.SequenceEqual(new[] { "--protocol=fortinet", "--reconnect-timeout=120", "https://vpn.yildiz.edu.tr:443/" }), "Fixed official endpoint, protocol and bounded native reconnect");
    Require(!plan.UseShellExecute && !plan.RedirectStandardInput, "Interactive credentials, no shell");
    var elevated = await VpnLaunchPlan.CreateElevatedInteractiveAsync(executable, digest, true, CancellationToken.None);
    Require(elevated.UseShellExecute && elevated.Verb == "runas", "Explicit Windows UAC for upstream engine");
    Require(elevated.ArgumentList.SequenceEqual(new[] {"--protocol=fortinet","--no-dtls","https://vpn.yildiz.edu.tr:443/"}), "Exact live-tested profile, no credentials or TLS override");
    Require(!elevated.RedirectStandardInput && !elevated.RedirectStandardOutput && !elevated.RedirectStandardError, "Upstream owns interactive authentication");
    var remembered = await VpnLaunchPlan.CreateElevatedInteractiveAsync(executable, digest, true, CancellationToken.None, "test-user");
    Require(remembered.ArgumentList.SequenceEqual(new[] {"--protocol=fortinet","--no-dtls","--user=test-user","https://vpn.yildiz.edu.tr:443/"}), "Only optional account identifier, never password");
    foreach (var invalid in new[] {"", "a b", "a\n--no-cert-check", "a\"b", new string('a',65)})
    {
        bool rejected = false;
        try { await VpnLaunchPlan.CreateElevatedInteractiveAsync(executable,digest,true,CancellationToken.None,invalid); }
        catch (ArgumentException) { rejected = true; }
        Require(rejected,"Invalid remembered identifier rejected");
    }
    bool elevatedDenied = false;
    try { await VpnLaunchPlan.CreateElevatedInteractiveAsync(executable, digest, false, CancellationToken.None); }
    catch (InvalidOperationException) { elevatedDenied = true; }
    Require(elevatedDenied, "Authorization required for elevated plan");
    var desktop = await VpnLaunchPlan.CreateDesktopAsync(executable, digest, true, "test-user", CancellationToken.None);
    Require(desktop.ArgumentList.SequenceEqual(new[] { "--non-inter", "--passwd-on-stdin", "--user=test-user", "--protocol=fortinet", "--reconnect-timeout=120", "https://vpn.yildiz.edu.tr:443/" }), "Restricted desktop arguments");
    Require(desktop.RedirectStandardInput && desktop.RedirectStandardOutput && desktop.RedirectStandardError && !desktop.UseShellExecute && !desktop.CreateNoWindow, "Pipe-based input and private console support");
    var worker = await VpnLaunchPlan.CreateWorkerAsync(executable, digest, true, "test-user", CancellationToken.None);
    Require(worker.ArgumentList.SequenceEqual(new[] { "--non-inter", "--passwd-on-stdin", "--user=test-user", "--protocol=fortinet", "--no-dtls", "https://vpn.yildiz.edu.tr:443/" }), "Worker uses fixed HTTPS-only profile without fresh login retry");
    Require(worker.RedirectStandardInput && !worker.UseShellExecute, "Worker sends password only through stdin");
    bool invalidUserRejected = false;
    try { await VpnLaunchPlan.CreateDesktopAsync(executable, digest, true, "a\nb", CancellationToken.None); }
    catch (ArgumentException) { invalidUserRejected = true; }
    Require(invalidUserRejected, "Reject multiline account name");
}
finally { Directory.Delete(temp, true); }
var recovery = new RecoveryPolicy();
var generation = recovery.Generation;
foreach (var expected in new[] { 3, 6, 12, 24, 48, 60, 60 })
{
    Require(recovery.Observe(generation, false), "Current generation accepted");
    Require(recovery.Current.NextCheck == TimeSpan.FromSeconds(expected), "Bounded backoff");
}
Require(recovery.Current.SaveWarning && recovery.Current.Phase == RecoveryPhase.AttentionRequired, "Persistent outage");
var newGeneration = recovery.Invalidate();
Require(!recovery.Observe(generation, true), "Reject stale success after network change");
Require(recovery.Current.SaveWarning, "Retain warning during network change");
Require(recovery.Observe(newGeneration, true), "Accept fresh measurement");
Require(recovery.Current.Phase == RecoveryPhase.Healthy && !recovery.Current.SaveWarning, "Fresh success clears warning");
Require(recovery.Current.NextCheck == TimeSpan.FromSeconds(15), "Normal cadence");
var sleeping = recovery.Invalidate(true);
Require(!recovery.Observe(sleeping, true) && recovery.Current.Phase == RecoveryPhase.Suspended, "Suspend rejects measurements");
var resumed = recovery.Invalidate();
Require(!recovery.Observe(sleeping, true) && recovery.Observe(resumed, true), "Resume needs fresh generation");
var today = new DateOnly(2026, 12, 13);
var reminder = BorrowReminder.Create(today.AddDays(5), today);
Require(reminder.Evaluate(today) == BorrowReminderState.Reported, "Reported only");
Require(reminder.Evaluate(today.AddDays(3)) == BorrowReminderState.DueSoon, "Two-day warning");
Require(reminder.Evaluate(today.AddDays(5)) == BorrowReminderState.DueSoon, "Return day is warning");
Require(reminder.Evaluate(today.AddDays(6)) == BorrowReminderState.Expired, "Date passed");
Require(reminder.Evaluate(today.AddDays(-1)) == BorrowReminderState.Invalid, "Clock rollback detected");
Require(new BorrowReminder(today.AddDays(31), today).Evaluate(today) == BorrowReminderState.Invalid, "Invalid stored range");
try { BorrowReminder.Create(today.AddDays(31), today); throw new Exception("Overlong reminder accepted"); }
catch (ArgumentOutOfRangeException) { }
try { BorrowReminder.Create(today.AddDays(-1), today); throw new Exception("Past reminder accepted"); }
catch (ArgumentOutOfRangeException) { }
var notices = new NoticePolicy();
Require(notices.ObserveNetwork(false, false) == NetworkNotice.None, "First failure quiet");
Require(notices.ObserveNetwork(false, true) == NetworkNotice.Outage, "Outage notification");
Require(notices.ObserveNetwork(false, true) == NetworkNotice.None, "Outage deduplication");
Require(notices.ObserveNetwork(true, false) == NetworkNotice.Restored, "Recovery notification");
Require(notices.ObserveNetwork(true, false) == NetworkNotice.None, "Recovery deduplication");
Require(!notices.ShouldNotifyBorrow(reminder, today), "Not due yet");
Require(notices.ShouldNotifyBorrow(reminder, today.AddDays(3)), "Due notification");
Require(!notices.ShouldNotifyBorrow(reminder, today.AddDays(3)), "Same-day deduplication");
Require(notices.ShouldNotifyBorrow(reminder, today.AddDays(4)), "Next day reminder");
Require(notices.ShouldNotifyBorrow(reminder, today.AddDays(6)), "Expired reminder");
Require(!notices.ShouldNotifyBorrow(null, today.AddDays(6)), "Cleared reminder");
Require(ConfigurationCheck.Classify(null) == ConfigurationMatch.Missing, "Missing config");
Require(ConfigurationCheck.Classify("25734@10.250.255.10") == ConfigurationMatch.ExpectedOnly, "Expected config");
Require(ConfigurationCheck.Classify("25734@10.250.255.10;secret-internal-host") == ConfigurationMatch.ExpectedAndOther, "Mixed config");
Require(ConfigurationCheck.Classify("secret-internal-host") == ConfigurationMatch.OtherOnly, "Other config");
Require(ConfigurationCheck.Classify("25734@10.250.255.100") == ConfigurationMatch.OtherOnly, "Exact match only");
var report = new DiagnosticSummary(DateTimeOffset.UtcNow, RouteKind.FortinetCandidate, true, DnsStatus.Resolved,
    ConfigurationMatch.ExpectedOnly, ConfigurationMatch.Missing, ConfigurationMatch.OtherOnly,
    new[] {good,bad}, gatewayUp).ToReport();
Require(report.Contains("TCP 25735: 1/2 successful"), "Report counts");
Require(!report.Contains("secret-internal-host"), "No raw values");
Require(report.Contains("not license checkout"), "No false license claim");
using (var publisher = System.Security.Cryptography.RSA.Create(3072))
{
    var data = new byte[] {1,2,3,4};
    var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data));
    var update = new UpdateManifest("0.8.1","Tunix-Connect-0.8.1-win-x64-setup.exe", data.Length, hash);
    var json = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(update);
    var signature = publisher.SignData(json, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
    var verified = UpdateVerifier.VerifyManifest(json, signature, publisher, new Version(0,8,0));
    using var package = new MemoryStream(data);
    await UpdateVerifier.VerifyPackageAsync(verified, package, CancellationToken.None);
    try { UpdateVerifier.VerifyManifest(json, signature, publisher, new Version(0,8,1)); throw new Exception("Downgrade or same-version accepted"); }
    catch (InvalidDataException) { }
    using var wrongKey = System.Security.Cryptography.RSA.Create(3072);
    try { UpdateVerifier.VerifyManifest(json, signature, wrongKey, new Version(0,8,0)); throw new Exception("Wrong signer accepted"); }
    catch (System.Security.Cryptography.CryptographicException) { }
    using var changed = new MemoryStream(new byte[] {1,2,3,5});
    try { await UpdateVerifier.VerifyPackageAsync(verified, changed, CancellationToken.None); throw new Exception("Tampered package accepted"); }
    catch (System.Security.Cryptography.CryptographicException) { }
}
var uncertain = new RecoveryPolicy();
Require(uncertain.ObserveUnknown(uncertain.Generation), "Unknown accepted for current generation");
Require(!uncertain.Current.SaveWarning, "First uncertain measurement quiet");
Require(uncertain.ObserveUnknown(uncertain.Generation) && uncertain.Current.SaveWarning, "Repeated uncertainty warns");
var resetGeneration = uncertain.Invalidate();
Require(!uncertain.ObserveUnknown(resetGeneration - 1), "Stale unknown rejected");
Require(uncertain.Observe(resetGeneration, true) && !uncertain.Current.SaveWarning, "Fresh success clears uncertainty");
using (var badStream = new MemoryStream(new byte[] {1,2,3}))
{
    try { await UpdateVerifier.VerifyPackageAsync(new UpdateManifest("0.9.1", "x", 3, "bad"), badStream, CancellationToken.None); throw new Exception("Malformed digest accepted"); }
    catch (InvalidDataException) { }
}
var engineDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(engineDir);
try
{
    var inventory = new Dictionary<string,string>();
    foreach (var name in new[] {"openconnect.exe","wintun.dll","vpnc-script-win.js","list-system-keys.exe"})
    {
        var content = System.Text.Encoding.UTF8.GetBytes(name);
        await File.WriteAllBytesAsync(Path.Combine(engineDir,name),content);
        inventory[name] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content));
    }
    var manifestBytes = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new EngineManifest("9.21",inventory));
    using (var manifestStream = new MemoryStream(manifestBytes))
        Require(await EngineInventory.VerifyAsync(engineDir,manifestStream,CancellationToken.None) == inventory["openconnect.exe"], "Full payload verified");
    await File.WriteAllTextAsync(Path.Combine(engineDir,"Uninstall OpenConnect.exe"),"never executed");
    await File.WriteAllTextAsync(Path.Combine(engineDir,"Online Documentation.url"),"never opened");
    using (var manifestStream = new MemoryStream(manifestBytes))
        Require(await EngineInventory.VerifyAsync(engineDir,manifestStream,CancellationToken.None,true) == inventory["openconnect.exe"], "Observed installed layout");
    await File.WriteAllTextAsync(Path.Combine(engineDir,"list-system-keys.exe"),"tampered helper");
    using (var manifestStream = new MemoryStream(manifestBytes))
    {
        try { await EngineInventory.VerifyAsync(engineDir,manifestStream,CancellationToken.None,true); throw new Exception("Modified helper accepted"); }
        catch (System.Security.Cryptography.CryptographicException) { }
    }
    await File.WriteAllBytesAsync(Path.Combine(engineDir,"list-system-keys.exe"),System.Text.Encoding.UTF8.GetBytes("list-system-keys.exe"));
    File.Delete(Path.Combine(engineDir,"list-system-keys.exe"));
    using (var manifestStream = new MemoryStream(manifestBytes))
    {
        try { await EngineInventory.VerifyAsync(engineDir,manifestStream,CancellationToken.None,true); throw new Exception("Missing helper accepted"); }
        catch (InvalidDataException) { }
    }
    await File.WriteAllBytesAsync(Path.Combine(engineDir,"list-system-keys.exe"),System.Text.Encoding.UTF8.GetBytes("list-system-keys.exe"));
    await File.WriteAllTextAsync(Path.Combine(engineDir,"other.exe"),"unexpected executable");
    using (var manifestStream = new MemoryStream(manifestBytes))
    {
        try { await EngineInventory.VerifyAsync(engineDir,manifestStream,CancellationToken.None,true); throw new Exception("Unexpected executable accepted"); }
        catch (InvalidDataException) { }
    }
    File.Delete(Path.Combine(engineDir,"other.exe"));
    await File.WriteAllTextAsync(Path.Combine(engineDir,"unknown.dll"),"not approved");
    using (var manifestStream = new MemoryStream(manifestBytes))
    {
        try { await EngineInventory.VerifyAsync(engineDir,manifestStream,CancellationToken.None,true); throw new Exception("Unapproved library accepted"); }
        catch (InvalidDataException) { }
    }
    File.Delete(Path.Combine(engineDir,"unknown.dll"));
    File.Delete(Path.Combine(engineDir,"Uninstall OpenConnect.exe"));
    File.Delete(Path.Combine(engineDir,"Online Documentation.url"));
    await File.WriteAllTextAsync(Path.Combine(engineDir,"wintun.dll"),"tampered");
    using (var manifestStream = new MemoryStream(manifestBytes))
    {
        try { await EngineInventory.VerifyAsync(engineDir,manifestStream,CancellationToken.None); throw new Exception("Modified driver accepted"); }
        catch (System.Security.Cryptography.CryptographicException) { }
    }
}
finally { Directory.Delete(engineDir,true); }
Require(LicenseSourceEvidence.Classify("25734@localhost") == LicenseSourceKind.Local,"Local endpoint");
Require(LicenseSourceEvidence.Classify("25734@10.250.255.10") == LicenseSourceKind.University,"YTÜ endpoint");
Require(LicenseSourceEvidence.Classify("25734@127.0.0.1;25734@10.250.255.10") == (LicenseSourceKind.Local|LicenseSourceKind.University),"Mixed endpoints");
Require(LicenseSourceEvidence.Classify("25734@[::1]") == LicenseSourceKind.Local,"IPv6 loopback");
Require(LicenseSourceEvidence.Classify("25734@10.250.255.100") == LicenseSourceKind.Other,"No substring match");
Require(LicenseSourceEvidence.Classify("C:\\license.lic") == LicenseSourceKind.Other,"File source not assumed valid");
Require(LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceKind.University),"University-only source evidence");
Require(!LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceKind.University|LicenseSourceKind.Unreadable),"Unreadable source needs official verification");
Require(!LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceKind.University|LicenseSourceKind.Local),"Mixed source needs official verification");
Require(!LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceKind.None),"Absent source needs official verification");
var dailyToday = new DateOnly(2026,12,13);
var dailyReminder = BorrowReminder.Create(dailyToday.AddDays(10),dailyToday);
Require(DailyStartPolicy.Choose(dailyReminder,dailyToday,LicenseSourceKind.University,true)==BorrowStartChoice.TryOffline,"Remembered offline preference");
Require(DailyStartPolicy.Choose(dailyReminder,dailyToday,LicenseSourceKind.University,false)==BorrowStartChoice.Ask,"Ask by default");
Require(DailyStartPolicy.Choose(dailyReminder,dailyToday.AddDays(10),LicenseSourceKind.University,true)==BorrowStartChoice.Ask,"Ask on due date");
Require(DailyStartPolicy.Choose(dailyReminder,dailyToday.AddDays(11),LicenseSourceKind.University,true)==BorrowStartChoice.Online,"Expired reminder cannot choose offline");
Require(DailyStartPolicy.Choose(dailyReminder,dailyToday,LicenseSourceKind.University|LicenseSourceKind.Local,true)==BorrowStartChoice.Online,"Mixed source cannot choose offline");
Require(DailyStartPolicy.Choose(null,dailyToday,LicenseSourceKind.University,true)==BorrowStartChoice.Online,"No reported loan");
Require(DailyStartPolicy.Choose(dailyReminder,dailyToday,LicenseSourceKind.University,true,retryOnline:true)==BorrowStartChoice.Online,"Explicit retry does not repeat offline preference");
Console.WriteLine("All core checks passed.");
sealed class FakeProbe : IPortProbe
{
    public Task<PortResult> CheckAsync(IPAddress address, int port, CancellationToken cancellationToken) => Task.FromResult(new PortResult(port, Reachability.Reachable, TimeSpan.Zero));
}
