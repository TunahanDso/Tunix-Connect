using System.ComponentModel;
using System.Windows;
using Tunix.Connect.Desktop;
using Tunix.Connect.Core;
using Tunix.Connect.Security;
using System.Security;

namespace Tunix.Connect.VpnWorker;
public partial class WorkerWindow : Window
{
    private readonly IndependentVpnSession session = new();
    private bool preparing, exitRequested, shown;
    private readonly VpnCredentialVault vault = new();

    public WorkerWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            shown = true;
            SetControls();
            if (!WorkerPolicy.ReleaseEnabled) State.Text = "İmzalı kurulum ve yetki incelemesi tamamlanmadı. Canlı VPN devre dışı.";
            else if (!WorkerPolicy.Elevated) State.Text = "Onaylı yetkili Worker kurulumu gerekli.";
        };
        Closing += ClosingWindow;
        Closed += (_, _) => { if (shown) Application.Current.Shutdown(); };
    }
    private void SetControls()
    {
        bool allowed = WorkerPolicy.ReleaseEnabled && WorkerPolicy.Elevated && !preparing && !session.Busy;
        Connect.IsEnabled = Authorized.IsEnabled = Account.IsEnabled = Secret.IsEnabled = allowed;
        RememberSecret.IsEnabled = ForgetSecret.IsEnabled = allowed;
        Disconnect.IsEnabled = session.Running;
    }
    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (!WorkerPolicy.ReleaseEnabled || !WorkerPolicy.Elevated || preparing || session.Busy || Authorized.IsChecked != true) return;
        string account = Account.Text.Trim();
        if (!VpnLaunchPlan.IsRememberableUsername(account)) { State.Text = "Geçerli YTÜ kullanıcı adı gerekli."; return; }
        bool useVault = RememberSecret.IsChecked == true;
        using var entered = Secret.SecurePassword;
        Secret.Clear();
        preparing = true;
        SetControls();
        try
        {
            State.Text = "Motor ve dosyalar doğrulanıyor.";
            var engine = await WorkerPolicy.VerifyAsync(CancellationToken.None);
            if (exitRequested) return;
            // No vault access before all privileged release/installation gates pass.
            // A blank password uses the saved entry only with explicit opt-in.
            using SecureString? password = entered.Length > 0 ? entered.Copy() : useVault ? vault.Read(account) : null;
            if (password is null || password.Length == 0) { State.Text = "Parola gerekli veya bu hesap için kayıt yok."; return; }
            if (useVault && entered.Length > 0)
            {
                if (MessageBox.Show("Parola bu Windows hesabının Kimlik Bilgileri Yöneticisi’ne kaydedilsin mi? Kaydetme, başarılı VPN girişi anlamına gelmez.", "Parolayı hatırla", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;
                vault.Save(account, password);
            }
            preparing = false;
            var code = await session.RunAsync(engine.Path, engine.Digest, true, account, password, () =>
            {
                State.Text = "Motor çalışıyor; gerçek ağ erişimi henüz doğrulanmadı.";
                SetControls();
                if (exitRequested) session.RequestStop();
            }, CancellationToken.None, workerProfile: true);
            State.Text = $"Motor kapandı (kod {code}). Ağ rotaları ve erişim yeniden doğrulanmalı.";
        }
        catch (Exception) { State.Text = "VPN başlatılamadı; güvenlik şartları atlanmadı."; }
        finally
        {
            preparing = false;
            SetControls();
            if (exitRequested) Close();
        }
    }
    private void ForgetSecret_Click(object sender, RoutedEventArgs e)
    {
        if (!WorkerPolicy.ReleaseEnabled || !WorkerPolicy.Elevated || preparing || session.Busy) return;
        try { vault.Forget(); RememberSecret.IsChecked = false; Secret.Clear(); State.Text = "Kayıtlı parola kaldırıldı."; }
        catch (Exception) { State.Text = "Parola kaldırılamadı; Windows Kimlik Bilgileri Yöneticisi’ni kontrol et."; }
    }
    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        if (!session.Running) return;
        if (MessageBox.Show("CAD çalışmalarını kaydettiysen VPN bağlantısı kesilsin mi?", "Tunix VPN", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        State.Text = session.RequestStop() ? "Normal kapanış bekleniyor." : "Kapatma sinyali gönderilemedi; zorla sonlandırılmadı.";
    }
    private void ClosingWindow(object? sender, CancelEventArgs e)
    {
        if (!preparing && !session.Busy) return;
        e.Cancel = true;
        exitRequested = true;
        if (session.Running) session.RequestStop();
        State.Text = "VPN motorunun normal kapanışı bekleniyor.";
    }
}
