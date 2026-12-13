using System.Drawing;
using Forms = System.Windows.Forms;

namespace Tunix.Connect.Desktop;

// Only created in the interactive user's session. All callbacks dispatch to the WPF UI.
internal sealed class TrayAgent : IDisposable
{
    private readonly Forms.NotifyIcon icon;
    private readonly Forms.ContextMenuStrip menu = new();
    private bool disposed;
    public TrayAgent(Action open, Action refresh, Action exit)
    {
        menu.Items.Add("Tunix Connect'i aç", null, (_, _) => open());
        menu.Items.Add("Bağlantıyı kontrol et", null, (_, _) => refresh());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Tunix Connect'ten çık", null, (_, _) => exit());
        icon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Tunix Connect · Irmak Edition",
            ContextMenuStrip = menu
        };
        icon.DoubleClick += (_, _) => open();
        icon.Visible = true;
    }
    public void SetStatus(string text)
    {
        if (!disposed) icon.Text = text.Length > 63 ? text[..63] : text;
    }
    public void Notify(string title, string message, bool warning = false)
    {
        if (disposed) return;
        icon.ShowBalloonTip(5000, title, message, warning ? Forms.ToolTipIcon.Warning : Forms.ToolTipIcon.Info);
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        icon.Visible = false;
        icon.Dispose();
        menu.Dispose();
    }
}
