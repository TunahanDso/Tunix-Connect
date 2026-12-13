using System.Windows;
using System.Windows.Controls;

namespace Tunix.Connect.VpnWorker;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length == 1 && e.Args[0] == "--self-test")
        {
            try
            {
                var w = new WorkerWindow();
                if (w.FindName("Secret") is not PasswordBox ||
                    w.FindName("Connect") is not Button connect || connect.IsEnabled ||
                    w.FindName("Disconnect") is not Button disconnect || disconnect.IsEnabled ||
                    WorkerPolicy.ReleaseEnabled)
                    throw new InvalidOperationException("Unsafe default worker state.");
                w.Close();
                Shutdown(0);
            }
            catch (Exception) { Shutdown(1); }
            return;
        }
        if (e.Args.Length == 2 && e.Args[0] == "--verify-installation")
        {
            try { InstallProbe.RunAsync(e.Args[1]).GetAwaiter().GetResult(); Shutdown(0); }
            catch (Exception) { Shutdown(1); }
            return;
        }
        if (e.Args.Length != 0) { Shutdown(2); return; }
        var window = new WorkerWindow();
        MainWindow = window;
        window.Show();
    }
}
