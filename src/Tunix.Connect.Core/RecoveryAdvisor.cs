namespace Tunix.Connect.Core;

public enum ConnectionDiagnosis { Ready, Checking, GatewayUnreachable, LicensePathUnavailable, PartialLicensePath, Unknown }
public enum RecoveryAdvice { None, CheckInternetAndVpn, CheckVpnOrLicenseServer, CheckLicensePorts, RepeatMeasurement }

public sealed record DiagnosticResult(ConnectionDiagnosis Diagnosis, RecoveryAdvice Advice);

public static class RecoveryAdvisor
{
    // Gateway reachability is evidence, not proof of VPN tunnel state.
    public static DiagnosticResult Evaluate(LicenseHealth health, PortResult? gateway)
    {
        if (health.NetworkReady) return new(ConnectionDiagnosis.Ready, RecoveryAdvice.None);
        if (health.Manager.State == Reachability.Unknown || health.Vendor.State == Reachability.Unknown)
            return new(ConnectionDiagnosis.Unknown, RecoveryAdvice.RepeatMeasurement);
        if (health.Manager.State == Reachability.Reachable || health.Vendor.State == Reachability.Reachable)
            return new(ConnectionDiagnosis.PartialLicensePath, RecoveryAdvice.CheckLicensePorts);
        if (gateway?.State == Reachability.Reachable)
            return new(ConnectionDiagnosis.LicensePathUnavailable, RecoveryAdvice.CheckVpnOrLicenseServer);
        if (gateway?.State is Reachability.Failed or Reachability.TimedOut)
            return new(ConnectionDiagnosis.GatewayUnreachable, RecoveryAdvice.CheckInternetAndVpn);
        return new(ConnectionDiagnosis.Unknown, RecoveryAdvice.RepeatMeasurement);
    }
}
