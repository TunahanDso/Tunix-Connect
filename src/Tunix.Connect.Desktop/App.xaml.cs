using System.Windows;

namespace Tunix.Connect.Desktop;
public partial class App : Application
{
    private Mutex? instance;
    private bool ownsInstance;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length == 1 && e.Args[0] == "--ui-smoke-test")
        {
            try { UiSmokeTest.Run(); Shutdown(0); }
            catch (Exception) { Shutdown(1); }
            return;
        }
        instance = new Mutex(false, @"Local\Tunix.Connect.IrmakEdition");
        try { ownsInstance = instance.WaitOne(0); }
        catch (AbandonedMutexException) { ownsInstance = true; }
        if (!ownsInstance)
        {
            MessageBox.Show("Tunix Connect zaten çalışıyor. Sistem tepsisinden açabilirsin.");
            Shutdown();
            return;
        }
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        if (MainWindow is MainWindow window) window.AllowExit();
        base.OnSessionEnding(e);
    }
    protected override void OnExit(ExitEventArgs e)
    {
        if (ownsInstance) instance?.ReleaseMutex();
        instance?.Dispose();
        base.OnExit(e);
    }
}
