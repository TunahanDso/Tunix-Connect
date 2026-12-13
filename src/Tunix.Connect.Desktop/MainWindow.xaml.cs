using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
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
    private readonly DispatcherTimer borrowTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    private readonly BorrowReminderStore borrowStore = new();
    private CancellationTokenSource? activeCheck;
    private bool started, closed, suspended, pending, ready, allowExit, hideNoticeShown;
    private TrayAgent? tray;
    private readonly NoticePolicy notices = new();
    private UiPreferences preferences = new();
    private bool preferencesLoaded;
    private readonly ElevatedVpnSession vpn = new();
    private bool vpnExitRequested, vpnPreparing, engineInstalling;
    private CancellationTokenSource? engineSetupCancellation, vpnLaunchCancellation, smartCancellation;
    private bool smartBusy;
    private bool cadLaunchRequested, offlineLaunchPending, retryOnline;
    private DateTimeOffset cadLaunchTime;
    private const string AccountKey = @"Software\Tunix Connect\Account";
    private string? vpnAccount;
    private bool accountRemembered, accountChoiceMade;

    public MainWindow()
    {
        InitializeComponent();
        timer.Tick += TimerTick;
        borrowTimer.Tick += BorrowTimerTick;
        Loaded += OnLoaded;
        Closed += OnClosed;
        Closing += OnClosing;
    }
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (started || closed) return;
        started = true;
        LoadPreferences();
        LoadAccount();
        if (BundledEngine.Available)
        {
            EngineStatus.Text = File.Exists(Path.Combine(BundledEngine.InstalledDirectory, "openconnect.exe")) ? "OpenConnect 9.21 bulundu · bağlantı öncesi bütünlük doğrulanır." : "OpenConnect motoru henüz kurulmadı.";
            EngineSetupButton.Visibility = Visibility.Visible;
            EngineCheck.Visibility = Visibility.Visible;
            EngineTools.IsExpanded = !File.Exists(Path.Combine(BundledEngine.InstalledDirectory,"openconnect.exe"));

        }
        try { tray = new TrayAgent(() => Post(ShowFromTray), () => Post(() => Refresh_Click(this, new RoutedEventArgs())), () => Post(ExitApplication)); }
        catch (Exception) { tray = null; }
        LoadBorrowReminder();
        RefreshLicenseSource();
        RenderCadStatus();
        borrowTimer.Start();
        NetworkChange.NetworkAddressChanged += AddressChanged;
        NetworkChange.NetworkAvailabilityChanged += AvailabilityChanged;
        SystemEvents.PowerModeChanged += PowerChanged;
        Invalidate();
    }
    // Only the user identifier is retained, and only after explicit consent.
    // The protected upstream console owns passwords and any additional authentication.
    private void LoadAccount()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AccountKey, false);
            var value = key?.GetValue("Username") as string;
            if (VpnLaunchPlan.IsRememberableUsername(value))
            {
                vpnAccount = value;
                accountRemembered = accountChoiceMade = true;
            }
        }
        catch (Exception) { /* Interactive login remains available. */ }
        RenderAccount();
    }
    private void RenderAccount()
    {
        AccountStatus.Text = accountRemembered ? "Kullanıcı adı bu Windows hesabında hatırlanıyor." :
            vpnAccount is not null ? "Kullanıcı adı yalnızca bu oturumda kullanılacak." : "Kayıtlı kullanıcı adı yok.";
    }
    private bool ChooseAccount()
    {
        if (accountChoiceMade) return true;
        var dialog = new Window
        {
            Owner = this, Title = "YTÜ hesabı", Width = 365, Height = 285,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false
        };
        dialog.SetResourceReference(BackgroundProperty, "CanvasBrush");
        dialog.SetResourceReference(ForegroundProperty, "TextBrush");
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = "İstersen kendi YTÜ kullanıcı adını bir kez gir. Boş bırakırsan motor giriş ekranında sorulur. Parola saklanmaz.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,10) });
        var name = new TextBox { Text = vpnAccount ?? "", MaxLength = 64, MinHeight = 32 };
        panel.Children.Add(name);
        var remember = new CheckBox { Content = "Bu Windows hesabında kullanıcı adımı hatırla", Margin = new Thickness(0,10,0,10), IsChecked = false };
        remember.SetResourceReference(ForegroundProperty, "TextBrush");
        panel.Children.Add(remember);
        var accept = new Button { Content = "Devam et", IsDefault = true };
        var cancel = new Button { Content = "Vazgeç", IsCancel = true };
        accept.Click += (_, _) =>
        {
            var value = name.Text.Trim();
            if (value.Length != 0 && !VpnLaunchPlan.IsRememberableUsername(value))
            { MessageBox.Show(dialog, "Geçerli YTÜ kullanıcı adını gir veya boş bırak."); return; }
            try
            {
                if (remember.IsChecked == true && value.Length > 0)
                {
                    using var key = Registry.CurrentUser.CreateSubKey(AccountKey);
                    key.SetValue("Username", value, RegistryValueKind.String);
                    accountRemembered = true;
                }
                else
                {
                    using var key = Registry.CurrentUser.OpenSubKey(AccountKey, true);
                    key?.DeleteValue("Username", false);
                    accountRemembered = false;
                }
                vpnAccount = value.Length == 0 ? null : value;
                accountChoiceMade = true;
                RenderAccount();
                dialog.DialogResult = true;
            }
            catch (Exception) { MessageBox.Show(dialog, "Hesap tercihi kaydedilemedi. Yeniden dene veya hatırlamayı seçmeden devam et."); }
        };
        panel.Children.Add(accept);
        panel.Children.Add(cancel);
        dialog.Content = panel;
        return dialog.ShowDialog() == true;
    }
    private void ForgetAccount_Click(object sender, RoutedEventArgs e)
    {
        if (smartBusy || vpn.Busy || vpnPreparing || engineInstalling) return;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AccountKey, true);
            key?.DeleteValue("Username", false);
            vpnAccount = null;
            accountChoiceMade = accountRemembered = false;
            RenderAccount();
        }
        catch (Exception) { MessageBox.Show("Kayıtlı kullanıcı adı silinemedi."); }
    }
    private void LoadPreferences()
    {
        try { preferences = UiPreferencesStore.Read(); }
        catch (Exception) { PreferencesStatus.Text = "Ayar dosyası okunamadı; varsayılanlar kullanılıyor."; }
        ThemeChoice.SelectedIndex = preferences.LightTheme ? 1 : 0;
        NetworkNotices.IsChecked = preferences.NetworkNotifications;
        BorrowNotices.IsChecked = preferences.BorrowNotifications;
        PreferOffline.IsChecked = preferences.PreferOffline;
        SkipBorrowOffer.IsChecked = preferences.SkipBorrowOffer;
        ThemeManager.Apply(preferences.LightTheme);
        preferencesLoaded = true;
    }
    private void Preferences_Changed(object sender, RoutedEventArgs e)
    {
        if (!preferencesLoaded) return;
        preferences = new(ThemeChoice.SelectedIndex == 1, NetworkNotices.IsChecked == true, BorrowNotices.IsChecked == true, PreferOffline.IsChecked == true, SkipBorrowOffer.IsChecked == true);
        ThemeManager.Apply(preferences.LightTheme);
        try { UiPreferencesStore.Write(preferences); PreferencesStatus.Text = "Ayarlar kaydedildi."; }
        catch (Exception) { PreferencesStatus.Text = "Ayarlar bu oturumda geçerli; diske kaydedilemedi."; }
    }
    public void AllowExit() => allowExit = true;
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (smartBusy && (allowExit || tray is null))
        {
            e.Cancel = true;
            smartCancellation?.Cancel();
            engineSetupCancellation?.Cancel();
            if (vpnPreparing) vpnLaunchCancellation?.Cancel();
            FlowStatus.Text = "Hazırlık iptal ediliyor. Açık resmi pencereleri normal şekilde kapat.";
            ShowFromTray();
            return;
        }
        if (engineInstalling && (allowExit || tray is null))
        {
            e.Cancel = true;
            engineSetupCancellation?.Cancel();
            VpnState.Text = "Motor kurulumu sürüyor; yükleyiciyi normal şekilde kapat.";
            ShowFromTray();
            return;
        }
        if ((vpn.Busy || vpnPreparing) && (allowExit || tray is null))
        {
            e.Cancel = true;
            vpnExitRequested = true;
            if (vpnPreparing) vpnLaunchCancellation?.Cancel();
            VpnState.Text = "VPN penceresinde Ctrl+C ile oturumu normal kapat.";
            ShowFromTray();
            Navigation.SelectedIndex = 1;
            return;
        }
        if (allowExit || tray is null) return;
        e.Cancel = true;
        HideToTray();
    }
    private void HideToTray()
    {
        if (tray is null) { WindowState = WindowState.Minimized; return; }
        Hide();
        if (!hideNoticeShown)
        {
            hideNoticeShown = true;
            tray.Notify("Tunix Connect", "Bağlantı takibi sistem tepsisinde devam ediyor.");
        }
    }
    private void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }
    private void ExitApplication()
    {
        allowExit = true;
        Close();
    }
    private void Diagnostics_Click(object sender, RoutedEventArgs e)
    {
        if (closed || suspended) return;
        var window = new DiagnosticsWindow { Owner = this };
        window.ShowDialog();
    }
    private void Releases_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://github.com/TunahanDso/Tunix-Connect/releases") { UseShellExecute = true })?.Dispose();
        }
        catch (Exception) { MessageBox.Show("Yayın sayfası açılamadı."); }
    }
    private void HideToTray_Click(object sender, RoutedEventArgs e) => HideToTray();
    private void Exit_Click(object sender, RoutedEventArgs e) => ExitApplication();
    private void OnClosed(object? sender, EventArgs e)
    {
        closed = true;
        tray?.Dispose();
        tray = null;
        timer.Stop();
        timer.Tick -= TimerTick;
        borrowTimer.Stop();
        borrowTimer.Tick -= BorrowTimerTick;
        activeCheck?.Cancel();
        if (started)
        {
            NetworkChange.NetworkAddressChanged -= AddressChanged;
            NetworkChange.NetworkAvailabilityChanged -= AvailabilityChanged;
            SystemEvents.PowerModeChanged -= PowerChanged;
        }
        if (started) Application.Current.Shutdown();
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
        if (e.Mode == PowerModes.Suspend) Post(() => { suspended = true; smartCancellation?.Cancel(); engineSetupCancellation?.Cancel(); if (vpnPreparing) vpnLaunchCancellation?.Cancel(); borrowTimer.Stop(); Invalidate(); });
        else if (e.Mode == PowerModes.Resume) Post(() => { suspended = false; RenderBorrowReminder(); borrowTimer.Start(); Invalidate(); });
    }
    private void Invalidate()
    {
        if (closed) return;
        policy.Invalidate(suspended);
        timer.Stop();
        ready = false;
        Launch.IsEnabled = !smartBusy && !suspended;
        pending = !suspended;
        activeCheck?.Cancel();
        Status.Text = suspended ? "Uyku modu" : "Bağlantı yeniden değerlendiriliyor";
        tray?.SetStatus(suspended ? "Tunix Connect · Uyku modu" : "Tunix Connect · Kontrol ediliyor");
        Status.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "MutedBrush");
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
        RenderCadStatus();
        await RefreshAsync();
    }
    private async Task<bool> RefreshAsync()
    {
        if (closed || suspended || activeCheck is not null) return false;
        timer.Stop();
        pending = false;
        ready = false;
        Launch.IsEnabled = !smartBusy && !suspended;
        var generation = policy.Generation;
        bool measurementObserved = false;
        using var check = new CancellationTokenSource();
        activeCheck = check;
        try
        {
            var health = await monitor.CheckAsync(check.Token);
            // Warn immediately after the license measurements, even if gateway DNS is slow.
            if (closed || check.IsCancellationRequested || !policy.Observe(generation, health.NetworkReady)) return false;
            measurementObserved = true;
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
            // Do not count twice if the license measurement already completed.
            if (!measurementObserved) policy.ObserveUnknown(generation);
            Warning.Text = policy.Current.SaveWarning ? "Ağ durumu doğrulanamıyor. SOLIDWORKS açıksa çalışmalarını mümkünse kaydet." : "";
            if (preferences.NetworkNotifications && notices.ObserveNetwork(false, policy.Current.SaveWarning) == NetworkNotice.Outage)
                tray?.Notify("Ağ durumu doğrulanamıyor", "SOLIDWORKS açıksa çalışmalarını mümkünse kaydet.", true);
            ready = false;
            Status.Text = "Ölçüm tamamlanamadı";
            Status.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "WarningBrush");
            tray?.SetStatus("Tunix Connect · Ölçüm tamamlanamadı");
            Detail.Text = "Ağ durumu doğrulanamadı; yeniden kontrol edilecek.";
            Manager.Text = "Ana lisans portu (25734): —";
            Vendor.Text = "İkinci lisans portu (25735): —";
            Gateway.Text = "VPN ağ geçidi: —";
            Checked.Text = "";
            Recovery.Text = $"Sonraki kontrol: {policy.Current.NextCheck.TotalSeconds:F0} sn";
            pending = false;
            return false;
        }
        finally
        {
            activeCheck = null;
            if (!closed && !suspended)
            {
                Launch.IsEnabled = !smartBusy && !suspended;
                Schedule(pending ? TimeSpan.FromSeconds(1) : policy.Current.NextCheck);
            }
        }
    }
    private void RenderHealth(LicenseHealth health)
    {
        Status.Text = health.NetworkReady ? "YTÜ ağı erişilebilir" : "YTÜ ağına erişim eksik";
        Status.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, health.NetworkReady ? "SuccessBrush" : "WarningBrush");
        Detail.Text = health.NetworkReady ? "İki TCP portu erişilebilir. Lisans kaynağı ve alımı ayrıca doğrulanmalıdır." : "VPN ağ geçidi kontrol ediliyor.";
        Manager.Text = $"Ana lisans portu (25734): {Describe(health.Manager)}";
        Vendor.Text = $"İkinci lisans portu (25735): {Describe(health.Vendor)}";
        Checked.Text = $"Son kontrol: {health.CheckedAt.LocalDateTime:HH:mm:ss}";
        var state = policy.Current;
        tray?.SetStatus(health.NetworkReady ? "Tunix Connect · Ağ hazır" : "Tunix Connect · Ağ erişimi eksik");
        var notice = notices.ObserveNetwork(health.NetworkReady, state.SaveWarning);
        if (preferences.NetworkNotifications && notice == NetworkNotice.Outage)
            tray?.Notify("Lisans ağına erişim kesildi", "SOLIDWORKS açıksa çalışmalarını mümkünse kaydet. Bağlantı yeniden ölçülüyor.", true);
        else if (preferences.NetworkNotifications && notice == NetworkNotice.Restored)
            tray?.Notify("Ağ erişimi geri geldi", "Lisans portları yeniden erişilebilir. Gerçek lisans durumunu SOLIDWORKS doğrular.");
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
    // One explicit action owns the preparation sequence. Monitoring never starts a VPN.
    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (closed || suspended || smartBusy || engineInstalling || vpnPreparing) return;
        RenderCadStatus();
        if (CadRunning()) { FlowStatus.Text = "SOLIDWORKS zaten açık."; RenderCadStatus(); return; }
        if (cadLaunchRequested && DateTimeOffset.UtcNow - cadLaunchTime < TimeSpan.FromSeconds(30))
        { FlowStatus.Text = "SOLIDWORKS başlatma isteği zaten gönderildi."; return; }
        smartBusy = true;
        using var cancellation = new CancellationTokenSource();
        smartCancellation = cancellation;
        SetSmartBusy(true);
        var token = cancellation.Token;
        try
        {
            FlowStatus.Text = "Lisans ve bağlantı denetleniyor…";
            RefreshLicenseSource();
            BorrowReminder? reminder = null;
            try { reminder = borrowStore.Read(); } catch (Exception) { }
            bool reportedBorrow = reminder?.Evaluate(Today) is BorrowReminderState.Reported or BorrowReminderState.DueSoon;
            var borrowChoiceAtStart = retryOnline ? BorrowStartChoice.Online : DailyStartPolicy.Choose(reminder, Today, LicenseSourceInspector.Inspect().Sources, preferences.PreferOffline);
            if (borrowChoiceAtStart != BorrowStartChoice.Online)
            {
                bool offline = borrowChoiceAtStart == BorrowStartChoice.TryOffline;
                if (!offline)
                {
                    var choice = MessageBox.Show(this,
                        $"Bildirilen iade tarihi: {reminder!.ReturnDate:dd.MM.yyyy}. Resmi istemcide YTÜ ödünç lisansın hâlâ geçerliyse VPN açmadan çalışabilirsin. Çevrimdışı başlat? Hayır: çevrimiçi hazırlık.",
                        "Ödünç lisans", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (choice == MessageBoxResult.Cancel) { FlowStatus.Text = "İşlem iptal edildi."; return; }
                    offline = choice == MessageBoxResult.Yes;
                }
                if (offline)
                {
                    token.ThrowIfCancellationRequested();
                    if (CadRunning() || closed || suspended) return;
                    if (!LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceInspector.Inspect().Sources))
                    { FlowStatus.Text = "Lisans kaynağı değişti; tekrar başla."; return; }
                    RequestCadLaunch("Yeni VPN oturumu açılmadı.", offline: true);
                    return;
                }
            }
            if (!await EnsureSmartNetworkAsync(token)) return;
            token.ThrowIfCancellationRequested();
            if (CadRunning()) { FlowStatus.Text = "SOLIDWORKS zaten açık."; return; }
            RefreshLicenseSource();
            if (!LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceInspector.Inspect().Sources))
            {
                FlowStatus.Text = "YTÜ lisans kaynağını resmi istemcide doğrula.";
                if (MessageBox.Show(this,
                    "Resmi istemcide Server List bölümünde 25734@10.250.255.10 adresini doğrula veya YTÜ'nün izin verdiği şekilde ekle. Diğer kaynakları kendiliğinden silme. License Usage ekranında YTÜ sunucusunu kontrol et.",
                    "İlk lisans kurulumu", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;
                OfficialLicenseClient.Open(this);
                if (MessageBox.Show(this, "Resmi istemcide yapılandırmayı tamamlayıp kaydet. İşlemi bitirdiğinde Tamam'a bas; Tunix tekrar denetleyecek.",
                    "Lisans kaynağını doğrula", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;
                RefreshLicenseSource();
                if (!LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceInspector.Inspect().Sources))
                {
                    FlowStatus.Text = "YTÜ kaynağı henüz tek ve kesin değil. Ayarları kontrol edip tekrar başla.";
                    return;
                }
            }
            token.ThrowIfCancellationRequested();
            if (!reportedBorrow && !preferences.SkipBorrowOffer)
            {
                var borrowChoice = MessageBox.Show(this,
                    "YTÜ izin veriyorsa resmi lisansı ödünç alarak daha sonra VPN'siz çalışabilirsin. Şimdi ödünç alma ekranı açılsın mı? Hayır: çevrimiçi çalış.",
                    "İlk çalışma", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (borrowChoice == MessageBoxResult.Cancel) { FlowStatus.Text = "İşlem iptal edildi."; return; }
                if (borrowChoice == MessageBoxResult.Yes)
                {
                    if (CadRunning()) { FlowStatus.Text = "Ödünç alma için SOLIDWORKS'ü normal kapat."; return; }
                    FlowStatus.Text = "Resmi ödünç alma işlemi bekleniyor.";
                    OfficialLicenseClient.Open(this);
                    if (!ConfirmSmartBorrow())
                    {
                        FlowStatus.Text = "Ödünç alma doğrulanmadı; mevcut lisansa dokunulmadı.";
                        if (MessageBox.Show(this, "Ödünç alma tamamlanmadı. Çevrimiçi çalışmaya devam edilsin mi?",
                            "Çalışmaya devam", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    }
                }
            }
            token.ThrowIfCancellationRequested();
            // Recheck immediately before the online launch; no optimistic success.
            FlowStatus.Text = "Son bağlantı ve lisans kaynağı kontrolü…";
            var health = await monitor.CheckAsync(token);
            if (!health.NetworkReady || !LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceInspector.Inspect().Sources))
            {
                FlowStatus.Text = "Bağlantı veya lisans kaynağı değişti. Yeniden başla.";
                return;
            }
            if (closed || suspended) return;
            if (CadRunning()) { FlowStatus.Text = "SOLIDWORKS zaten açık."; return; }
            RequestCadLaunch("YTÜ ağı ve lisans kaynağı kontrol edildi.");
        }
        catch (OperationCanceledException) { FlowStatus.Text = "Hazırlık iptal edildi veya bağlantı zaman aşımına uğradı."; }
        catch (Exception) { FlowStatus.Text = "Hazırlık tamamlanamadı. Durum özetini ve gelişmiş ayarları kontrol et."; }
        finally
        {
            smartCancellation = null;
            smartBusy = false;
            if (!closed) { SetSmartBusy(false); RefreshLicenseSource(); RenderBorrowReminder(); Invalidate(); }
        }
    }
    private void SetSmartBusy(bool busy)
    {
        Launch.IsEnabled = !busy && !suspended;
        UpdateLaunchCaption();
        ForgetAccount.IsEnabled = !busy && !vpn.Busy && !vpnPreparing && !engineInstalling;
        // Maintenance actions cannot race the guided workflow.
        for (int i = 1; i < Navigation.Items.Count; i++)
            if (Navigation.Items[i] is TabItem tab) tab.IsEnabled = !busy;
    }
    private async Task<bool> EnsureSmartNetworkAsync(CancellationToken token)
    {
        FlowStatus.Text = "YTÜ lisans ağı kontrol ediliyor…";
        if ((await monitor.CheckAsync(token)).NetworkReady) { FlowStatus.Text = "YTÜ lisans ağı erişilebilir; yeni VPN oturumu gerekmiyor."; return true; }
        if (AuthorizedVpn.IsChecked != true)
        {
            if (MessageBox.Show(this, "YTÜ alternatif VPN istemcisi kullanımına izin verdi mi? Yalnızca gerçekten izin varsa Evet'i seç.",
                "VPN yetkisi", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            { FlowStatus.Text = "YTÜ VPN izni doğrulanmadı."; return false; }
            AuthorizedVpn.IsChecked = true;
        }
        if (!BundledEngine.Available) { FlowStatus.Text = "Onaylı motor envanteri yok. Doğru kurulum paketini kullan."; return false; }
        if (!File.Exists(Path.Combine(BundledEngine.InstalledDirectory, "openconnect.exe")))
        {
            FlowStatus.Text = "İlk kullanım: doğrulanmış VPN motoru hazırlanıyor…";
            bool installed = await PrepareEngineAsync();
            token.ThrowIfCancellationRequested();
            if (!installed || !File.Exists(Path.Combine(BundledEngine.InstalledDirectory, "openconnect.exe")))
            { FlowStatus.Text = "Motor kurulumu tamamlanmadı."; return false; }
        }
        token.ThrowIfCancellationRequested();
        if (closed || suspended) return false;
        if (!vpn.Busy && !vpnPreparing && !ElevatedVpnSession.OtherEngineRunning())
        {
            FlowStatus.Text = "Windows onayı ve üniversite girişi bekleniyor…";
            _ = ConnectEngineAsync();
        }
        else FlowStatus.Text = "Mevcut VPN oturumu denetleniyor…";
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(2));
        while (true)
        {
            deadline.Token.ThrowIfCancellationRequested();
            if ((await monitor.CheckAsync(deadline.Token)).NetworkReady)
            { FlowStatus.Text = "YTÜ lisans ağı erişilebilir."; return true; }
            if (!vpn.Busy && !vpnPreparing && !ElevatedVpnSession.OtherEngineRunning())
            { FlowStatus.Text = "VPN oturumu kurulmadı. Motor durumunu kontrol et."; return false; }
            await Task.Delay(1500, deadline.Token);
        }
    }
    private bool ConfirmSmartBorrow()
    {
        var dialog = new Window
        {
            Owner = this, Title = "Ödünç lisans doğrulaması", Width = 365, Height = 310,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false
        };
        dialog.SetResourceReference(BackgroundProperty, "CanvasBrush");
        dialog.SetResourceReference(ForegroundProperty, "TextBrush");
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = "Resmi License Borrowing ekranında YTÜ ürününü ve Borrow işlemini kontrol et. Ürün Borrowed product licenses listesinde görünüyorsa gerçek iade tarihini aşağıya gir. Bu işlem yalnızca hatırlatıcı kaydeder.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) });
        var picker = new DatePicker { DisplayDateStart = DateTime.Today, DisplayDateEnd = DateTime.Today.AddDays(30), MinHeight = 34 };
        panel.Children.Add(picker);
        var save = new Button { Content = "Ödünç aldığımı doğrula ve devam et", IsDefault = true };
        var cancel = new Button { Content = "Tamamlanmadı", IsCancel = true };
        save.Click += (_, _) =>
        {
            if (picker.SelectedDate is not DateTime date) { MessageBox.Show(dialog, "Resmi ekrandaki tarihi seç."); return; }
            try
            {
                if (!LicenseSourceEvidence.HasOnlyUniversityEvidence(LicenseSourceInspector.Inspect().Sources))
                { MessageBox.Show(dialog, "YTÜ lisans kaynağı doğrulanmadı."); return; }
                borrowStore.Save(BorrowReminder.Create(DateOnly.FromDateTime(date), Today));
                BorrowDate.SelectedDate = date;
                RenderBorrowReminder();
                dialog.DialogResult = true;
            }
            catch (Exception) { MessageBox.Show(dialog, "İade tarihi kaydedilemedi."); }
        };
        panel.Children.Add(save);
        panel.Children.Add(cancel);
        dialog.Content = panel;
        return dialog.ShowDialog() == true;
    }
    private void UpdateLaunchCaption()
    {
        Launch.Content = smartBusy ? "Hazırlanıyor…" : retryOnline ? "VPN ile yeniden dene" : "Çalışmaya başla";
    }
    private void RequestCadLaunch(string context, bool offline = false)
    {
        retryOnline = false;
        offlineLaunchPending = offline;
        cadLaunchRequested = StartInstalled("SLDWORKS.exe", "SOLIDWORKS Corp/SOLIDWORKS/SLDWORKS.exe");
        cadLaunchTime = DateTimeOffset.UtcNow;
        FlowStatus.Text = cadLaunchRequested ? context + " Başlatma isteği gönderildi; lisans sonucu SOLIDWORKS’te." : "Başlatma tamamlanmadı.";
        if (!cadLaunchRequested) { retryOnline = offline; offlineLaunchPending = false; }
        RenderCadStatus();
        UpdateLaunchCaption();
    }
    private void RenderCadStatus()
    {
        try
        {
            if (CadRunning())
            {
                cadLaunchRequested = false;
                offlineLaunchPending = false;
                retryOnline = false;
                CadStatus.Text = "SOLIDWORKS işlemi çalışıyor · lisans sonucu uygulamada.";
            }
            else if (cadLaunchRequested && DateTimeOffset.UtcNow - cadLaunchTime < TimeSpan.FromSeconds(30))
                CadStatus.Text = "SOLIDWORKS başlatılıyor…";
            else
            {
                if (cadLaunchRequested && offlineLaunchPending)
                {
                    retryOnline = true;
                    FlowStatus.Text = "Çevrimdışı denemede SOLIDWORKS işlemi görülmedi. İstersen aynı düğmeyle VPN üzerinden yeniden dene.";
                }
                CadStatus.Text = retryOnline ? "SOLIDWORKS işlemi görülmedi · çevrimiçi deneme yapılabilir." : cadLaunchRequested ? "SOLIDWORKS işlemi görülmedi; uygulamayı kontrol et." : "SOLIDWORKS kapalı.";
                cadLaunchRequested = false;
                offlineLaunchPending = false;
            }
        }
        catch (Exception) { CadStatus.Text = "SOLIDWORKS işlem durumu okunamadı."; }
        UpdateLaunchCaption();
    }
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
    private void BorrowTimerTick(object? sender, EventArgs e) { RenderBorrowReminder(); RefreshLicenseSource(); RenderCadStatus(); }
    private void LoadBorrowReminder()
    {
        BorrowDate.DisplayDateStart = DateTime.Today;
        BorrowDate.DisplayDateEnd = DateTime.Today.AddDays(30);
        try
        {
            var reminder = borrowStore.Read();
            if (reminder is not null && reminder.ReturnDate >= Today && reminder.ReturnDate.DayNumber - Today.DayNumber <= 30)
                BorrowDate.SelectedDate = reminder.ReturnDate.ToDateTime(TimeOnly.MinValue);
        }
        catch (Exception) { /* Render displays the storage error. */ }
        RenderBorrowReminder();
    }
    private void RenderBorrowReminder()
    {
        try
        {
            var reminder = borrowStore.Read();
            var status = reminder?.Evaluate(Today) ?? BorrowReminderState.None;
            var date = reminder?.ReturnDate.ToString("dd.MM.yyyy");
            if (notices.ShouldNotifyBorrow(reminder, Today) && preferences.BorrowNotifications)
                tray?.Notify("Lisans iade tarihi hatırlatıcısı", $"Bildirilen tarih: {date}. Resmi lisans durumunu kontrol et.", true);
            BorrowStatus.Text = status switch
            {
                BorrowReminderState.None => "Kayıtlı iade tarihi yok.",
                BorrowReminderState.Reported => $"Bildirilen iade tarihi: {date}. Lisans doğrulanmadı.",
                BorrowReminderState.DueSoon => $"Dikkat: bildirilen iade tarihi {date}. Resmi lisans durumunu kontrol et.",
                BorrowReminderState.Expired => $"Bildirilen iade tarihi geçti ({date}). Resmi yöneticiyi kontrol et.",
                _ => "Tarih kaydı geçersiz; resmi yöneticiyi kontrol et."
            };
            BorrowStatus.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,
                status is BorrowReminderState.DueSoon or BorrowReminderState.Expired or BorrowReminderState.Invalid ? "WarningBrush" : "MutedBrush");
        }
        catch (Exception)
        {
            BorrowStatus.Text = "Hatırlatıcı okunamadı. Resmi lisans durumunu kontrol et.";
            BorrowStatus.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "WarningBrush");
        }
    }
    private void RecordBorrow_Click(object sender, RoutedEventArgs e)
    {
        if (BorrowDate.SelectedDate is not DateTime selected)
        {
            MessageBox.Show("Önce resmi lisans ekranında görünen iade tarihini seç.");
            return;
        }
        if (MessageBox.Show("Bu tarih resmi License Borrowing ekranından kontrol edildi mi? Yalnızca hatırlatıcı kaydedilecek.", "İade tarihi", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { borrowStore.Save(BorrowReminder.Create(DateOnly.FromDateTime(selected), Today)); retryOnline = false; UpdateLaunchCaption(); RenderBorrowReminder(); }
        catch (Exception) { MessageBox.Show("Tarih kaydedilemedi. Tarihi ve yerel dosya erişimini kontrol et."); }
    }
    private void ClearBorrow_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Bu yalnızca yerel hatırlatıcıyı kaldırır; gerçek lisansı iade etmez. Devam edilsin mi?", "Hatırlatıcı", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { borrowStore.Clear(); BorrowDate.SelectedDate = null; retryOnline = false; UpdateLaunchCaption(); RenderBorrowReminder(); }
        catch (Exception) { MessageBox.Show("Hatırlatıcı kaldırılamadı."); }
    }
    private void OfflineLaunch_Click(object sender, RoutedEventArgs e)
    {
        if (closed || suspended) return;
        if (CadRunning()) { MessageBox.Show("SOLIDWORKS zaten çalışıyor. Çevrimdışı açılış testi için önce normal şekilde kapat."); return; }
        string reminderText = "Doğrulanmış bir ödünç lisans bilgisi yok.";
        try
        {
            var reminder = borrowStore.Read();
            if (reminder is not null)
            {
                var state = reminder.Evaluate(Today);
                reminderText = state switch
                {
                    BorrowReminderState.Reported or BorrowReminderState.DueSoon =>
                        $"Bildirilen iade tarihi: {reminder.ReturnDate:dd.MM.yyyy}. Bu kayıt lisansın geçerliliğini kanıtlamaz.",
                    BorrowReminderState.Expired => "Bildirilen iade tarihi geçti. Resmi istemcide kontrol et.",
                    _ => "Hatırlatıcı geçersiz. Resmi istemcide kontrol et."
                };
            }
        }
        catch (Exception) { reminderText = "Hatırlatıcı okunamadı. Resmi istemciyi kontrol et."; }
        if (MessageBox.Show(reminderText + "\n\nSOLIDWORKS gerçek lisansı kendisi kontrol eder. Gerçek çevrimdışı test için VPN bağlantısının kapalı olduğundan ve resmi istemcide YTÜ ödünç lisansının bulunduğundan emin ol. Açmayı dene?", "Çevrimdışı başlatma", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            StartInstalled("SLDWORKS.exe", "SOLIDWORKS Corp/SOLIDWORKS/SLDWORKS.exe");
    }
    private void RefreshLicenseSource()
    {
        var evidence=LicenseSourceInspector.Inspect();
        var k=evidence.Sources;
        LicenseSource.Text = k == LicenseSourceKind.None ? "Lisans sunucusu ayarı bu konumlarda bulunmadı." :
            $"YTÜ: {(k.HasFlag(LicenseSourceKind.University) ? "tanımlı" : "görülmedi")} · Yerel: {(k.HasFlag(LicenseSourceKind.Local) ? "tanımlı" : "görülmedi")}" +
            (k.HasFlag(LicenseSourceKind.Other) ? " · Diğer kaynak var" : "") +
            (k.HasFlag(LicenseSourceKind.Unreadable) ? " · Bazı ayarlar okunamadı" : "");
        LocalLicense.Text = evidence.LocalListener switch
        {
            true => "Yerel 25734 portunda dinleyici var; lisans geçerliliği doğrulanmadı.",
            false => "Yerel 25734 portunda dinleyici görülmedi.",
            _ => "Yerel port durumu okunamadı."
        };
    }
    private void LicenseSource_Click(object sender, RoutedEventArgs e) => RefreshLicenseSource();
    private void CopyUniversityEndpoint_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(LicenseSourceEvidence.UniversityEndpoint);
            LicenseGuide.Text = "YTÜ adresi kopyalandı. Resmi istemcide Server List bölümünü kontrol et.";
        }
        catch(Exception) { LicenseGuide.Text = "Pano kullanılamadı; yukarıdaki YTÜ adresini elle kullanabilirsin."; }
    }
    private void ConfigureUniversity_Click(object sender, RoutedEventArgs e)
    {
        if (closed || suspended) return;
        if (CadRunning()) { MessageBox.Show("Önce çalışmalarını kaydedip SOLIDWORKS'ü kapat."); return; }
        if (MessageBox.Show("YTÜ'nün verdiği resmi ağ lisansını kullanmak için Server List bölümünde 25734@10.250.255.10 adresini doğrula; eksikse ve YTÜ bu ayarı yetkilendirdiyse Add ile ekle. Mevcut diğer sunucuları kendiliğinden silme. Sonra License Usage bölümünden YTÜ sunucusunu ve ürününü seçerek kontrol et. Tunix hiçbir lisans ayarını değiştirmez.", "YTÜ lisans kurulumu", MessageBoxButton.OKCancel, MessageBoxImage.Information)!=MessageBoxResult.OK) return;
        try { OfficialLicenseClient.Open(this); }
        catch(Exception) { MessageBox.Show("Resmi istemciyi Başlat menüsünden aç."); }
    }
    private void LicenseClient_Click(object sender, RoutedEventArgs e)
    {
        try { OfficialLicenseClient.Open(this); }
        catch(Exception) { MessageBox.Show("Lisans istemcisi açılamadı. Windows Başlat menüsündeki resmi istemciyi kullan."); }
    }
    private bool CadRunning()
    {
        var processes=Process.GetProcessesByName("SLDWORKS");
        try { return processes.Length!=0; }
        finally { foreach(var p in processes) p.Dispose(); }
    }
    private async void Borrow_Click(object sender, RoutedEventArgs e) => await BeginLicenseActionAsync(false);
    private async void ReturnBorrow_Click(object sender, RoutedEventArgs e) => await BeginLicenseActionAsync(true);
    private async Task BeginLicenseActionAsync(bool returning)
    {
        if(closed || suspended) return;
        BorrowAction.IsEnabled=ReturnAction.IsEnabled=false;
        try
        {
            if(CadRunning())
            {
                MessageBox.Show("Önce SOLIDWORKS çalışmalarını kaydet ve programı normal şekilde kapat. Lisans kullanımdayken işlem yapılamaz.");
                return;
            }
            using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var health=await monitor.CheckAsync(deadline.Token);
            if(closed || suspended) return;
            if(!health.NetworkReady)
            {
                MessageBox.Show("YTÜ lisans portlarına ulaşılamıyor. VPN bağlantısını kur ve yeniden dene.");
                Navigation.SelectedIndex=1;
                return;
            }
            RefreshLicenseSource();
            var evidence=LicenseSourceInspector.Inspect();
            if(!LicenseSourceEvidence.HasOnlyUniversityEvidence(evidence.Sources))
            {
                MessageBox.Show("YTÜ lisans kaynağı kesin değil veya birden fazla kaynak tanımlı. Resmi istemcinin Server List sekmesinden yetkili YTÜ sunucusunu doğrula. Tunix mevcut ayarları değiştirmez.");
                OfficialLicenseClient.Open(this);
                return;
            }
            if(CadRunning()) { MessageBox.Show("SOLIDWORKS çalışıyor. Önce normal şekilde kapat."); return; }
            LicenseGuide.Text = returning ? "Resmi istemcide iade sonucunu doğrula." : "Resmi istemcide ödünç ürün ve iade tarihini doğrula.";
            string guide=returning
                ? "License Borrowing sekmesinde ödünç ürünü seç, Return ve Refresh ile iade sonucunu doğrula. Sonra Tunix hatırlatıcısını kaldır."
                : "License Borrowing sekmesinde izin verilen ürünü ve tarihi seç, Borrow ve Refresh ile sonucu doğrula. Sonra Tunix'e resmi iade tarihini kaydet.";
            if(MessageBox.Show(guide,"Resmi lisans işlemi",MessageBoxButton.OKCancel,MessageBoxImage.Information)==MessageBoxResult.OK)
                OfficialLicenseClient.Open(this);
        }
        catch(Exception) { MessageBox.Show("Lisans işlemi hazırlanamadı. Resmi istemciyi ve bağlantıyı kontrol et."); }
        finally { if(!closed) BorrowAction.IsEnabled=ReturnAction.IsEnabled=true; }
    }
    private async void EngineCheck_Click(object sender, RoutedEventArgs e)
    {
        if (!BundledEngine.Available || vpn.Busy || vpnPreparing || engineInstalling || closed) return;
        vpnPreparing = true;
        SetVpnBusy(true);
        try
        {
            EngineStatus.Text = "Kurulu dosyalar doğrulanıyor…";
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await BundledEngine.VerifyInstalledAsync(deadline.Token);
            ProtectedEnginePath.Verify(Path.Combine(BundledEngine.InstalledDirectory, "openconnect.exe"));
            EngineStatus.Text = "Motor ve kurulum yetkileri doğrulandı.";
        }
        catch (DirectoryNotFoundException) { EngineStatus.Text = "Motor bulunamadı. Önce VPN motorunu hazırla."; }
        catch (System.Security.Cryptography.CryptographicException) { EngineStatus.Text = "Motor dosyası değiştirilmiş. Bağlantı engellendi."; }
        catch (InvalidDataException) { EngineStatus.Text = "Kurulu dosya düzeni onaylı envantere uymuyor. Bağlantı engellendi."; }
        catch (UnauthorizedAccessException) { EngineStatus.Text = "Motor dizininin yetkileri güvenli değil; bağlantı engellendi."; }
        catch (OperationCanceledException) { EngineStatus.Text = "Motor denetimi zaman aşımına uğradı."; }
        catch (Exception) { EngineStatus.Text = "Motor denetlenemedi; bağlantı doğrulanmadı."; }
        finally
        {
            vpnPreparing = false;
            if (!closed)
            {
                SetVpnBusy(false);
                if (vpnExitRequested) { vpnExitRequested = false; Close(); }
            }
        }
    }
    private async void EngineSetup_Click(object sender, RoutedEventArgs e) { await PrepareEngineAsync(); }
    private async Task<bool> PrepareEngineAsync()
    {
        if (!BundledEngine.Available || vpn.Busy || vpnPreparing || engineInstalling || closed) return false;
        if (ElevatedVpnSession.OtherEngineRunning())
        {
            EngineStatus.Text = "Motor çalışıyor. Kurulumdan önce mevcut VPN oturumunu normal kapat.";
            return false;
        }
        if (AuthorizedVpn.IsChecked != true)
        {
            EngineStatus.Text = "Önce üniversitenin alternatif istemci iznini doğrula.";
            return false;
        }
        if (MessageBox.Show("OpenConnect 9.21 resmi yükleyicisi indirilecek ve SHA-256 doğrulanacak. Mevcut bir OpenConnect kurulumu varsa değişebilir. CAD ve diğer VPN oturumlarını önce normal şekilde kapat. Devam edilsin mi?", "VPN motoru", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return false;
        engineInstalling = true;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        engineSetupCancellation = cancellation;
        EngineSetupButton.IsEnabled = false;
        SetVpnBusy(true);
        EngineStatus.Text = "Resmi motor indiriliyor ve doğrulanıyor…";
        try
        {
            int result = await EngineSetup.InstallAsync(() => MessageBox.Show(
                "İndirilen dosya sabit SHA-256 ile eşleşti. Resmi kurulum penceresi açılacak; Windows güvenlik uyarılarını atlama. Varsayılan Program Files/OpenConnect konumunu kullan.",
                "Doğrulanmış indirme", MessageBoxButton.OKCancel, MessageBoxImage.Information) == MessageBoxResult.OK, cancellation.Token);
            if (result == 0)
            {
                using var verificationDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var installed = await BundledEngine.VerifyInstalledAsync(verificationDeadline.Token);
                ProtectedEnginePath.Verify(installed.Path);
                EngineStatus.Text = "Motor ve kurulum yetkileri doğrulandı.";
                return true;
            }
            else EngineStatus.Text = $"Kurulum tamamlanmadı (kod {result}).";
        }
        catch (OperationCanceledException) { EngineStatus.Text = "Motor indirme işlemi iptal edildi veya zaman aşımı oluştu."; }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { EngineStatus.Text = "Windows kurulum onayı iptal edildi."; }
        catch (Exception) { EngineStatus.Text = "Motor kurulumu veya bütünlük denetimi başarısız. Güvenlik kontrolleri atlanmadı."; }
        finally
        {
            engineInstalling = false;
            engineSetupCancellation = null;
            if (!closed) { EngineSetupButton.IsEnabled = true; SetVpnBusy(false); }
        }
        return false;
    }
    private void SetVpnBusy(bool busy)
    {
        VpnConnect.IsEnabled = !busy && !engineInstalling;
        EngineSetupButton.IsEnabled = !busy && !engineInstalling;
        EngineCheck.IsEnabled = !busy && !engineInstalling;
        AuthorizedVpn.IsEnabled = !busy;
        ForgetAccount.IsEnabled = !busy && !smartBusy;
        VpnDisconnect.IsEnabled = busy && vpn.Busy && !vpnPreparing;
        Launch.IsEnabled = !smartBusy && !suspended;
    }
    private async void VpnConnect_Click(object sender, RoutedEventArgs e) => await ConnectEngineAsync();
    private async Task ConnectEngineAsync()
    {
        if (closed || suspended || vpn.Busy || vpnPreparing || engineInstalling) return;
        if (!BundledEngine.Available || !File.Exists(Path.Combine(BundledEngine.InstalledDirectory,"openconnect.exe")))
        {
            VpnState.Text = "Önce VPN motorunu hazırla.";
            return;
        }
        if (AuthorizedVpn.IsChecked != true) { VpnState.Text = "YTÜ alternatif istemci izni gerekli."; return; }
        if (ElevatedVpnSession.OtherEngineRunning())
        {
            VpnState.Text = "OpenConnect zaten çalışıyor. Mevcut oturumu kullan veya normal şekilde kapat.";
            Invalidate();
            return;
        }
        if (!ChooseAccount()) { VpnState.Text = "Hesap seçimi iptal edildi."; return; }
        if (MessageBox.Show("Yalnızca doğrulanmış OpenConnect motoru yönetici izni isteyecek. Parolanı açılan motor penceresine gir. Sertifika uyarısını kabul etme. Tunix ve SOLIDWORKS normal kullanıcı olarak kalır.", "Tunix VPN", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;
        vpnPreparing = true;
        SetVpnBusy(true);
        VpnState.Text = "Motor ve kurulum izinleri doğrulanıyor.";
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            vpnLaunchCancellation = deadline;
            var code = await vpn.RunAsync(true, () =>
            {
                vpnPreparing = false;
                EngineStatus.Text = "Motor ve kurulum yetkileri doğrulandı.";
                VpnState.Text = "Motor penceresi açık. Girişini orada tamamla; ağ erişimi ayrıca ölçülür.";
                SetVpnBusy(true);
                Invalidate();
            }, deadline.Token, vpnAccount);
            VpnState.Text = code is int result ? $"Motor kapandı (kod {result})." : "Motor artık çalışmıyor; çıkış kodu okunamadı.";
        }
        catch (OperationCanceledException) { VpnState.Text = "VPN hazırlığı iptal edildi veya zaman aşımına uğradı."; }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { VpnState.Text = "Windows yönetici onayı iptal edildi."; }
        catch (UnauthorizedAccessException) { VpnState.Text = "Motor dizini veya dosya yetkileri güvenli değil. Bağlantı engellendi."; }
        catch (Exception) { VpnState.Text = "VPN başlatılamadı. Motor doğrulamasını ve Windows onayını kontrol et."; }
        finally
        {
            vpnLaunchCancellation = null;
            vpnPreparing = false;
            if (!closed)
            {
                SetVpnBusy(false);
                Invalidate();
                if (vpnExitRequested) { vpnExitRequested = false; Close(); }
            }
        }
    }
    private void VpnDisconnect_Click(object sender, RoutedEventArgs e)
    {
        VpnState.Text = "Çalışmalarını kaydet; OpenConnect penceresinde Ctrl+C ile normal çıkış yap.";
        MessageBox.Show("SOLIDWORKS çalışmalarını kaydet. Açık OpenConnect penceresine geç ve Ctrl+C tuşlarına bas. Oturum kapanışı tamamlanana kadar pencereyi zorla kapatma.", "VPN bağlantısını kes", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private bool StartInstalled(string executable, string relativePath)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), relativePath);
        if (!File.Exists(path))
        {
            var dialog = new OpenFileDialog { Filter = $"{executable}|{executable}", CheckFileExists = true, Multiselect = false, Title = "Kurulu resmi uygulamayı seç", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) };
            if (dialog.ShowDialog(this) != true) return false;
            path = dialog.FileName;
            if (MessageBox.Show("Seçtiğin dosyanın resmi üreticiye ait kurulu uygulama olduğundan emin ol. Bu sürüm üretici imzasını doğrulamaz. Açmak istiyor musun?", "Uygulama seçimi", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return false;
        }
        if (!string.Equals(Path.GetFileName(path), executable, StringComparison.OrdinalIgnoreCase)) return false;
        try { using var launched = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(path)! }); return launched is not null; }
        catch (Exception) { MessageBox.Show("Uygulama başlatılamadı. Kurulumu kontrol et.", "Tunix Connect"); return false; }
    }
}
