using System.Globalization;
using System.Text;

namespace Tunix.Connect.Core;

public enum ConfigurationMatch { Missing, ExpectedOnly, ExpectedAndOther, OtherOnly, Unreadable }
public enum RouteKind { Unknown, NoRoute, FortinetCandidate, TunnelCandidate, Other }
public enum DnsStatus { Unknown, Resolved, Failed, TimedOut }

public static class ConfigurationCheck
{
    public const string Expected = "25734@10.250.255.10";
    // Only classify values. Never emit arbitrary server names or file paths.
    public static ConfigurationMatch Classify(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return ConfigurationMatch.Missing;
        var entries = value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (entries.Length == 0) return ConfigurationMatch.Missing;
        if (!entries.Any(x => string.Equals(x, Expected, StringComparison.OrdinalIgnoreCase))) return ConfigurationMatch.OtherOnly;
        return entries.All(x => string.Equals(x, Expected, StringComparison.OrdinalIgnoreCase))
            ? ConfigurationMatch.ExpectedOnly : ConfigurationMatch.ExpectedAndOther;
    }
}
public sealed record DiagnosticSummary(DateTimeOffset CheckedAt, RouteKind Route,
    bool? FortinetAdapterUp, DnsStatus Dns, ConfigurationMatch Registry64,
    ConfigurationMatch Registry32, ConfigurationMatch ProcessEnvironment,
    IReadOnlyList<LicenseHealth> Samples, PortResult Gateway)
{
    public string ToReport()
    {
        var report = new StringBuilder();
        report.AppendLine("Tunix Connect — diagnostic report v0.6");
        report.AppendLine($"UTC: {CheckedAt.UtcDateTime:O}");
        report.AppendLine($"Route candidate: {Route}");
        report.AppendLine($"Fortinet adapter up: {FortinetAdapterUp?.ToString() ?? "Unknown"}");
        report.AppendLine($"Gateway DNS: {Dns}");
        report.AppendLine($"SNL registry 64-bit: {Registry64}");
        report.AppendLine($"SNL registry 32-bit: {Registry32}");
        report.AppendLine($"Process environment SW_D_LICENSE_FILE: {ProcessEnvironment}");
        report.AppendLine($"Gateway 443: {Gateway.State}");
        for (int i = 0; i < Samples.Count; i++)
        {
            var s = Samples[i];
            report.AppendLine($"Sample {i+1}: 25734={s.Manager.State}; 25735={s.Vendor.State}");
        }
        foreach (var port in new[] {25734,25735})
        {
            var results = Samples.Select(s => port == 25734 ? s.Manager : s.Vendor).ToArray();
            var good = results.Where(s => s.State == Reachability.Reachable).Select(s => s.Elapsed.TotalMilliseconds).ToArray();
            report.AppendLine($"TCP {port}: {good.Length}/{results.Length} successful");
            if (good.Length > 0)
                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "Connect latency ms: min={0:F0}, mean={1:F0}, max={2:F0}", good.Min(), good.Average(), good.Max()));
        }
        report.AppendLine("TCP success is not license checkout. Route/adapter classification is heuristic. Short samples are not long-term stability proof.");
        report.AppendLine("No user names, passwords, arbitrary addresses, adapter names, raw registry values or device identifiers included.");
        return report.ToString();
    }
}
