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
            Require(window.FindName("VpnPassword") is PasswordBox, "Masked VPN input required.");
            Require(window.FindName("VpnDisconnect") is Button stop && !stop.IsEnabled, "No active provider initially.");
            var launch = window.FindName("Launch") as Button;
            Require(launch is not null && !launch.IsEnabled, "Unverified online launch must be disabled.");
            foreach (var light in new[] { false, true })
            {
                ThemeManager.Apply(light);
                Require(Application.Current.Resources["CanvasBrush"] is SolidColorBrush, "Theme resource missing.");
                foreach (var size in new[] { new Size(390,420), new Size(600,720), new Size(900,800) })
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
