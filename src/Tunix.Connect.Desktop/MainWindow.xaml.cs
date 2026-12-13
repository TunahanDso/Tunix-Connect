using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Tunix.Connect.Core;

namespace Tunix.Connect.Desktop;

public partial class MainWindow : Window
{
    private readonly LicenseMonitor monitor = new(new TcpPortProbe(TimeSpan.FromSeconds(3)));
    private readonly GatewayProbe gatewayProbe = new();
    private readonly RecoveryPolicy policy = new();
    private readonly DispatcherTimer timer = new();
    private CancellationTokenSource? activeCheck;
    private bool started, closed, suspended, pending, ready;

    public MainWindow()
    {
        InitializeComponent();
        timer.Tick += TimerTick;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (started || closed) return;
        started = true;
        NetworkChange.NetworkAddressChanged += AddressChanged;
        NetworkChange.NetworkAvailabilityChanged += AvailabilityChanged;
        SystemEvents.PowerModeChanged += PowerChanged;
        Invalidate();
    }
    private void OnClosed(object? sender, EventArgs e)
    {
        closed = true;
        timer.Stop();
        timer.Tick -= TimerTick;
        activeCheck?.Cancel();
        if (!started) return;
        NetworkChange.NetworkAddressChanged -= AddressChanged;
        NetworkChange.NetworkAvailabilityChanged -= AvailabilityChanged;
        SystemEvents.PowerModeChanged -= PowerChanged;
    }
    private void Post(Action action)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        _ = Dispatcher.InvokeAsync(() => { if (!closed) action(); });
    }
    private void AddressChanged(object? sender, EventArgs e) => Post(() => { if (!suspended) Invalidate(); });
    private void AvailabilityChanged(object? sender, NetworkAvailabilityEventArgs e) => Post(() => { if (!suspended) Invalidate(); });
    private void PowerChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend) Post(() => { suspended = true; Invalidate(); });
        else if (e.Mode == PowerModes.Resume) Post(() => { suspended = false; Invalidate(); });
    }
    private void Invalidate()
    {
        if (closed) return;
        policy.Invalidate(suspended);
        timer.Stop();
        ready = false;
        Launch.IsEnabled = false;
        pending = !suspended;
        activeCheck?.Cancel();
        Status.Text = suspended ? "Uyku modu" : "Bağlantı yeniden değerlendiriliyor";
        Status.Foreground = new SolidColorBrush(Color.FromRgb(170,184,204));
        Detail.Text = suspended ? "Uyandıktan sonra otomatik kontrol yapılacak." : "Önceki ölçümler artık geçerli değil.";
        Manager.Text = "Ana lisans portu (25734): —";
        Vendor.Text = "İkinci lisans portu (25735): —";
        Gateway.Text = "VPN ağ geçidi: —";
        Checked.Text = "";
        Recovery.Text = suspended ? "Kontroller duraklatıldı." : "Ağ değişikliğinden sonra yeniden ölçüm.";
        Warning.Text = policy.Current.SaveWarning ? "SOLIDWORKS açıksa çalışmalarını mümkünse kaydet." : "";
        if (activeCheck is null && !suspended) Schedule(TimeSpan.FromSeconds(1));
    }
    private void Schedule(TimeSpan delay)
    {
        timer.Stop();
        if (closed || suspended) return;
        timer.Interval = delay;
        timer.Start();
    }
    private async void TimerTick(object? sender, EventArgs e)
    {
        timer.Stop();
        await RefreshAsync();
    }
    private async Task<bool> RefreshAsync()
    {
        if (closed || suspended || activeCheck is not null) return false;
        timer.Stop();
        pending = false;
        ready = false;
        Launch.IsEnabled = false;
        var generation = policy.Generation;
        using var check = new CancellationTokenSource();
        activeCheck = check;
        try
        {
            var health = await monitor.CheckAsync(check.Token);
            // Warn immediately after the license measurements, even if gateway DNS is slow.
            if (closed || check.IsCancellationRequested || !policy.Observe(generation, health.NetworkReady)) return false;
            RenderHealth(health);
            PortResult? gateway = null;
            if (!health.NetworkReady) gateway = await gatewayProbe.CheckAsync(check.Token);
            if (closed || check.IsCancellationRequested || generation != policy.Generation) return false;
            Gateway.Text = gateway is null ? "VPN ağ geçidi: Ek kontrol gerekmedi" : $"VPN ağ geçidi (443): {Describe(gateway)}";
            var advice = RecoveryAdvisor.Evaluate(health, gateway).Advice;
            if (!health.NetworkReady) Detail.Text = advice switch
            {
                RecoveryAdvice.CheckInternetAndVpn => "İnternet, DNS veya VPN ağ geçidi sorunu olabilir.",
                RecoveryAdvice.CheckVpnOrLicenseServer => "VPN ağ geçidi erişilebilir; tünel, rota veya lisans sunucusu kontrol edilmeli.",
                RecoveryAdvice.CheckLicensePorts => "Lisans portlarından biri erişilemiyor. Üniversite ağı veya sunucu sorunu olabilir.",
                _ => "Bağlantı tekrar ölçülecek."
            };
            ready = health.NetworkReady;
            return ready;
        }
        catch (OperationCanceledException) when (check.IsCancellationRequested) { return false; }
        catch (Exception)
        {
            if (closed || check.IsCancellationRequested || generation != policy.Generation) return false;
            // Unknown measurement is not proof of VPN or server failure.
            // Do not carry forward a previous successful reading.
            ready = false;
            Status.Text = "Ölçüm tamamlanamadı";
            Detail.Text = "Ağ durumu doğrulanamadı; yeniden kontrol edilecek.";
            Manager.Text = "Ana lisans portu (25734): —";
            Vendor.Text = "İkinci lisans portu (25735): —";
            Gateway.Text = "VPN ağ geçidi: —";
            Checked.Text = "";
            Recovery.Text = "10 saniye sonra yeniden denenecek.";
            pending = false;
            return false;
        }
        finally
        {
            activeCheck = null;
            if (!closed && !suspended)
            {
                Launch.IsEnabled = ready && !pending;
                Schedule(pending ? TimeSpan.FromSeconds(1) :
                    Status.Text == "Ölçüm tamamlanamadı" ? TimeSpan.FromSeconds(10) : policy.Current.NextCheck);
            }
        }
    }
    private void RenderHealth(LicenseHealth health)
    {
        Status.Text = health.NetworkReady ? "Ağ bağlantısı hazır" : "Lisans ağına erişim eksik";
        Status.Foreground = new SolidColorBrush(health.NetworkReady ? Color.FromRgb(81,229,168) : Color.FromRgb(255,209,138));
        Detail.Text = health.NetworkReady ? "İki TCP portu erişilebilir. Lisans alımı SOLIDWORKS tarafından doğrulanır." : "VPN ağ geçidi kontrol ediliyor.";
        Manager.Text = $"Ana lisans portu (25734): {Describe(health.Manager)}";
        Vendor.Text = $"İkinci lisans portu (25735): {Describe(health.Vendor)}";
        Checked.Text = $"Son kontrol: {health.CheckedAt.LocalDateTime:HH:mm:ss}";
        var state = policy.Current;
        Recovery.Text = state.Phase switch
        {
            RecoveryPhase.Healthy => "Otomatik izleme aktif · 15 saniye",
            RecoveryPhase.AttentionRequired => $"Bağlantı henüz düzelmedi · sonraki kontrol {state.NextCheck.TotalSeconds:F0} sn",
            _ => $"Otomatik tekrar ölçüm · {state.NextCheck.TotalSeconds:F0} sn"
        };
        Warning.Text = state.SaveWarning ? "SOLIDWORKS açıksa çalışmalarını mümkünse kaydet. Programı zorla kapatma." : "";
    }
    private static string Describe(PortResult result) => result.State switch
    {
        Reachability.Reachable => $"Erişilebilir ({result.Elapsed.TotalMilliseconds:F0} ms)",
        Reachability.TimedOut => "Zaman aşımı",
        Reachability.Failed => "Erişilemedi",
        _ => "Bilinmiyor"
    };
    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (closed || suspended) return;
        Invalidate();
        if (activeCheck is null) await RefreshAsync();
    }
    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (closed || suspended || activeCheck is not null) return;
        if (await RefreshAsync() && ready && !closed && !suspended)
            StartInstalled("SLDWORKS.exe", "SOLIDWORKS Corp/SOLIDWORKS/SLDWORKS.exe");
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
