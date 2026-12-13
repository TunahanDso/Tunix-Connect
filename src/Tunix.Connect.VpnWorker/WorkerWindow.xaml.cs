using System.ComponentModel;
using System.Windows;
using Tunix.Connect.Desktop;

namespace Tunix.Connect.VpnWorker;
public partial class WorkerWindow : Window
{
    private readonly IndependentVpnSession session = new();
    private bool preparing, exitRequested, shown;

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
        Disconnect.IsEnabled = session.Running;
    }
    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (!WorkerPolicy.ReleaseEnabled || !WorkerPolicy.Elevated || preparing || session.Busy || Authorized.IsChecked != true) return;
        using var password = Secret.SecurePassword;
        if (password.Length == 0 || string.IsNullOrWhiteSpace(Account.Text)) return;
        Secret.Clear();
        preparing = true;
        SetControls();
        try
        {
            State.Text = "Motor ve dosyalar doğrulanıyor.";
            var engine = await WorkerPolicy.VerifyAsync(CancellationToken.None);
            if (exitRequested) return;
            preparing = false;
            var code = await session.RunAsync(engine.Path, engine.Digest, true, Account.Text.Trim(), password, () =>
            {
                State.Text = "Motor çalışıyor; gerçek ağ erişimi henüz doğrulanmadı.";
                SetControls();
                if (exitRequested) session.RequestStop();
            }, CancellationToken.None);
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
