using System.Windows;

namespace Tunix.Connect.Desktop;

public partial class DiagnosticsWindow : Window
{
    private readonly CancellationTokenSource lifetime = new();
    private bool closed, finished;
    public DiagnosticsWindow()
    {
        InitializeComponent();
        Loaded += Run;
        Closed += (_, _) => { closed = true; if (!finished) lifetime.Cancel(); };
    }
    private async void Run(object sender, RoutedEventArgs e)
    {
        Loaded -= Run;
        try
        {
            var summary = await Task.Run(() => WindowsDiagnostics.CollectAsync(lifetime.Token), lifetime.Token);
            if (closed) return;
            Report.Text = summary.ToReport();
            Info.Text = "Yerel rapor hazır. Kopyalamadan önce inceleyebilirsin. Hiçbir veri otomatik gönderilmez.";
            Copy.IsEnabled = true;
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception)
        {
            if (!closed) Info.Text = "Teşhis tamamlanamadı. Pencereyi kapatıp yeniden deneyebilirsin.";
        }
        finally { finished = true; lifetime.Dispose(); }
    }
    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(Report.Text); Info.Text = "Rapor panoya kopyalandı."; }
        catch (Exception) { Info.Text = "Pano kullanılamadı. Metni seçip elle kopyalayabilirsin."; }
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
