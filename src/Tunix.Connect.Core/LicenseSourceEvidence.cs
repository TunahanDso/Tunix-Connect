namespace Tunix.Connect.Core;

[Flags]
public enum LicenseSourceKind { None=0, University=1, Local=2, Other=4, Unreadable=8 }

// Configured endpoints, NOT the source of an actual checkout.
public static class LicenseSourceEvidence
{
    public const string UniversityEndpoint = "25734@10.250.255.10";
    // A conservative preflight, not proof of vendor checkout.
    public static bool HasOnlyUniversityEvidence(LicenseSourceKind sources) =>
        sources == LicenseSourceKind.University;
    public static LicenseSourceKind Classify(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return LicenseSourceKind.None;
        LicenseSourceKind result=LicenseSourceKind.None;
        foreach (var raw in value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var at = raw.IndexOf('@');
            if (at < 0 || raw.IndexOf('@',at+1)>=0 ||
                !int.TryParse(raw[..at],out var port) || port is < 1 or > 65535)
            { result |= LicenseSourceKind.Other; continue; }
            var host=raw[(at+1)..].Trim().Trim('[',']');
            if (port == 25734 && host == "10.250.255.10") result |= LicenseSourceKind.University;
            else if (host.Equals("localhost",StringComparison.OrdinalIgnoreCase) ||
                (System.Net.IPAddress.TryParse(host,out var address) && System.Net.IPAddress.IsLoopback(address)))
                result |= LicenseSourceKind.Local;
            else result |= LicenseSourceKind.Other;
        }
        return result;
    }
}
