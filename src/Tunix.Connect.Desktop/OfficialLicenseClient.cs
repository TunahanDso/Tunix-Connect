using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Windows;

namespace Tunix.Connect.Desktop;

// SOLIDWORKS 2024 help explicitly directs clients to the installed Start-menu shortcut.
// Never substitute the product activation wizard or license server administration tool.
internal static class OfficialLicenseClient
{
    private const string ClientName="SolidNetWork License Manager Client";
    public static string[] Find2024Shortcuts()
    {
        var paths=new List<string>();
        foreach(var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            Environment.GetFolderPath(Environment.SpecialFolder.Programs)})
        {
            if(string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
            try
            {
                foreach(var folder in Directory.EnumerateDirectories(root,"SOLIDWORKS*"))
                {
                    foreach(var shortcut in Directory.EnumerateFiles(folder,"*.lnk",SearchOption.TopDirectoryOnly))
                    {
                        var name=Path.GetFileNameWithoutExtension(shortcut);
                        if(name.Contains(ClientName,StringComparison.OrdinalIgnoreCase) &&
                            (name.Contains("2024",StringComparison.Ordinal) || Path.GetFileName(folder).Contains("2024",StringComparison.Ordinal)))
                            paths.Add(shortcut);
                    }
                }
            }
            catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        return paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
    public static void Open(Window owner)
    {
        var candidates=Find2024Shortcuts();
        if(candidates.Length==1)
        {
            if(MessageBox.Show(owner,"SOLIDWORKS 2024 için bulunan resmi istemci kısayolu açılacak. Başlat menüsündeki kurulu kısayol olduğundan emin ol.","Lisans istemcisi",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK) return;
            Process.Start(new ProcessStartInfo(candidates[0]){UseShellExecute=true})?.Dispose();
            return;
        }
        // Never guess an executable or use server/activation tools. Open the Start-menu
        // Programs folder so the user can identify the installed vendor client.
        MessageBox.Show(owner,"Tek bir 2024 istemci kısayolu bulunamadı. Başlat menüsünden SOLIDWORKS Tools 2024 > SolidNetWork License Manager Client 2024 öğesini aç. Server veya Activation Wizard seçme.","Lisans istemcisi",MessageBoxButton.OK,MessageBoxImage.Information);
        var folder=Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
        if(Directory.Exists(folder)) Process.Start(new ProcessStartInfo(folder){UseShellExecute=true})?.Dispose();
    }
}
