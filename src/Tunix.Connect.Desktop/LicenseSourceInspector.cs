using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using Microsoft.Win32;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

// Only read endpoint classifications and listener presence. Never read license files,
// borrow tokens, serial numbers or activation data. No registry/service writes.
internal static class LicenseSourceInspector
{
    private static LicenseSourceKind Read(RegistryHive hive, RegistryView view)
    {
        try
        {
            using var root=RegistryKey.OpenBaseKey(hive,view);
            using var key=root.OpenSubKey(@"SOFTWARE\FLEXlm License Manager",false);
            var v=key?.GetValue("SW_D_LICENSE_FILE",null,RegistryValueOptions.DoNotExpandEnvironmentNames);
            return v is null or string ? LicenseSourceEvidence.Classify(v as string) : LicenseSourceKind.Unreadable;
        }
        catch(Exception) { return LicenseSourceKind.Unreadable; }
    }
    public static (LicenseSourceKind Sources, bool? LocalListener) Inspect()
    {
        var kinds=LicenseSourceKind.None;
        foreach(var target in new[]{EnvironmentVariableTarget.Process,EnvironmentVariableTarget.User,EnvironmentVariableTarget.Machine})
        {
            try { kinds |= LicenseSourceEvidence.Classify(Environment.GetEnvironmentVariable("SW_D_LICENSE_FILE",target)); }
            catch(Exception) { kinds |= LicenseSourceKind.Unreadable; }
        }
        foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
            foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64}) kinds |= Read(hive,view);
        bool? listening=null;
        try
        {
            listening=IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x=>
                x.Port==25734 && (IPAddress.IsLoopback(x.Address) || x.Address.Equals(IPAddress.Any) || x.Address.Equals(IPAddress.IPv6Any)));
        }
        catch(Exception) {}
        return (kinds,listening);
    }
}
