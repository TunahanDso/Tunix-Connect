using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tunix.Connect.Desktop;

// No Show(), Loaded handlers, VPN probes, credentials, tray icon or external application launches.
internal static class UiSmokeTest
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    public static void Run()
    {
        var window = new MainWindow();
        try
        {
            var navigation = window.FindName("Navigation") as TabControl
                ?? throw new InvalidOperationException("Navigation missing.");
            Require(navigation.Items.Count == 4, "Four tabs required.");
            Require(window.Width == 460 && window.Height == 630 && window.ResizeMode == ResizeMode.CanMinimize, "Compact non-maximized desktop required.");
            Require(window.FindName("VpnPassword") is null, "Desktop must not collect elevated provider credentials.");
            Require(window.FindName("AccountStatus") is TextBlock && window.FindName("ForgetAccount") is Button, "Account preference must be visible and removable.");
            Require(window.FindName("HomeConnect") is null, "Duplicate home VPN action removed.");
            Require(window.FindName("FlowStatus") is TextBlock, "Live workflow status required.");
            Require(window.FindName("CadStatus") is TextBlock, "Observed CAD process status required.");
            Require(window.FindName("PreferOffline") is CheckBox offline && offline.IsChecked != true && window.FindName("SkipBorrowOffer") is CheckBox skip && skip.IsChecked != true, "Daily convenience must be opt-in.");
            Require(window.FindName("VpnDisconnect") is Button stop && !stop.IsEnabled, "No active provider initially.");
            Require(window.FindName("BorrowAction") is Button && window.FindName("ReturnAction") is Button, "Separate official borrow/return actions required.");
            Require(window.FindName("LicenseSource") is TextBlock, "Read-only source evidence required.");
            Require(window.FindName("CopyEndpoint") is Button && window.FindName("ConfigureUniversity") is Button, "Official first-time setup actions required.");
            var launch = window.FindName("Launch") as Button;
            Require(launch is not null && !launch.IsEnabled && (string)launch.Content == "Çalışmaya başla", "Single guided start action required.");
            foreach (var light in new[] { false, true })
            {
                ThemeManager.Apply(light);
                Require(Application.Current.Resources["CanvasBrush"] is SolidColorBrush, "Theme resource missing.");
                foreach (var size in new[] { new Size(460,630), new Size(460,660), new Size(460,720) })
                {
                    window.Width = size.Width;
                    window.Height = size.Height;
                    window.ApplyTemplate();
                    for (int tab = 0; tab < navigation.Items.Count; tab++)
                    {
                        navigation.SelectedIndex = tab;
                        window.Measure(size);
                        window.Arrange(new Rect(size));
                        window.UpdateLayout();
                        Require(navigation.SelectedIndex == tab, "Tab selection failed.");
                    }
                }
            }
            var dialog = new DiagnosticsWindow();
            try { dialog.ApplyTemplate(); Require(dialog.FindName("Report") is TextBox, "Diagnostic report missing."); }
            finally { dialog.Close(); }
        }
        finally { window.AllowExit(); window.Close(); }
    }
}
