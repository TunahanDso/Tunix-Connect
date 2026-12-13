using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

public partial class MainWindow : Window
{
    private readonly CancellationTokenSource lifetime = new();
    private readonly LicenseMonitor monitor = new(new TcpPortProbe(TimeSpan.FromSeconds(3)));
    private readonly ConnectionState state = new();
    private readonly GatewayProbe gatewayProbe = new();
    private bool busy;
    private bool ready;
    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await MonitorAsync();
        Closed += (_, _) => lifetime.Cancel();
    }
    private async Task MonitorAsync()
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
            await RefreshAsync();
            while (await timer.WaitForNextTickAsync(lifetime.Token)) await RefreshAsync();
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
    }
    private async Task RefreshAsync()
    {
        if (busy || lifetime.IsCancellationRequested) return;
        busy = true;
        Launch.IsEnabled = false;
        try
        {
            var health = await monitor.CheckAsync(lifetime.Token);
            if (lifetime.IsCancellationRequested) return;
            state.Observe(health);
            ready = health.NetworkReady;
            Launch.IsEnabled = ready;
            Status.Text = ready ? "Ağ bağlantısı hazır" : "Lisans ağına erişim eksik";
            Status.Foreground = new SolidColorBrush(ready ? Color.FromRgb(81,229,168) : Color.FromRgb(255,209,138));
            Detail.Text = ready ? "İki TCP portu erişilebilir. Lisans alımı SOLIDWORKS tarafından doğrulanır." : "VPN ağ geçidi kontrol ediliyor.";
            Warning.Text = state.SaveWarning ? "SOLIDWORKS açıksa çalışmalarını mümkünse kaydet. Programı zorla kapatma." : "";
            PortResult? gateway = null;
            if (!ready) gateway = await gatewayProbe.CheckAsync(lifetime.Token);
            if (lifetime.IsCancellationRequested) return;
            Gateway.Text = gateway is null ? "VPN ağ geçidi: Ek kontrol gerekmedi" : $"VPN ağ geçidi (443): {Describe(gateway)}";
            var diagnosis = RecoveryAdvisor.Evaluate(health, gateway);
            if (!ready) Detail.Text = diagnosis.Advice switch
            {
                RecoveryAdvice.CheckInternetAndVpn => "VPN ağ geçidi de erişilemiyor. İnternet, DNS veya ağ geçidi sorunu olabilir.",
                RecoveryAdvice.CheckVpnOrLicenseServer => "VPN ağ geçidi erişilebilir; tünel, yönlendirme veya lisans sunucusu kontrol edilmeli.",
                RecoveryAdvice.CheckLicensePorts => "Lisans portlarından biri erişilemiyor. Üniversite ağı veya sunucu sorunu olabilir.",
                _ => "Bağlantıyı yeniden kontrol et."
            };
            Manager.Text = $"Ana lisans portu (25734): {Describe(health.Manager)}";
            Vendor.Text = $"İkinci lisans portu (25735): {Describe(health.Vendor)}";
            Checked.Text = $"Son kontrol: {health.CheckedAt.LocalDateTime:HH:mm:ss}";
            Warning.Text = state.SaveWarning ? "SOLIDWORKS açıksa çalışmalarını mümkünse kaydet. Programı zorla kapatma." : "";
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception)
        {
            ready = false; Launch.IsEnabled = false;
            Status.Text = "Kontrol tamamlanamadı"; Detail.Text = "Yeniden kontrol edebilirsin.";
        }
        finally { busy = false; }
    }
    private static string Describe(PortResult result) => result.State switch
    {
        Reachability.Reachable => $"Erişilebilir ({result.Elapsed.TotalMilliseconds:F0} ms)",
        Reachability.TimedOut => "Zaman aşımı",
        Reachability.Failed => "Erişilemedi",
        _ => "Bilinmiyor"
    };
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();
    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        await RefreshAsync();
        if (ready) StartInstalled("SLDWORKS.exe", "SOLIDWORKS Corp/SOLIDWORKS/SLDWORKS.exe");
    }
    private void Borrow_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("SOLIDWORKS'ü kaydedip kapat. Yetkili üniversite ağına bağlan. License Borrowing sekmesinde ürünü ve süreyi seç, Borrow veya Return işlemini yap ve Refresh ile sonucu doğrula. Üniversite izinleri geçerlidir.", "Resmi lisans işlemi");
        StartInstalled("swlmwiz.exe", "SOLIDWORKS Corp/SolidNetWork License Manager/client/swlmwiz.exe");
    }
    private void Vpn_Click(object sender, RoutedEventArgs e) =>
        StartInstalled("FortiClient.exe", "Fortinet/FortiClient/FortiClient.exe");

    private void StartInstalled(string executable, string relativePath)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), relativePath);
        if (!File.Exists(path))
        {
            var dialog = new OpenFileDialog { Filter = $"{executable}|{executable}", CheckFileExists = true, Multiselect = false, Title = "Kurulu resmi uygulamayı seç" };
            if (dialog.ShowDialog(this) != true) return;
            path = dialog.FileName;
        }
        if (!string.Equals(Path.GetFileName(path), executable, StringComparison.OrdinalIgnoreCase)) return;
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(path)! }); }
        catch (Exception) { MessageBox.Show("Uygulama başlatılamadı. Kurulumu kontrol et.", "Tunix Connect"); }
    }
}
