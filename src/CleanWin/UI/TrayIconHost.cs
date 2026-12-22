using System;
using System.Runtime.InteropServices;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace CleanWin.UI;

public sealed class TrayIconHost : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly WinForms.ToolStripMenuItem _guardMenuItem;
    private readonly Drawing.Icon _icon;
    private IntPtr _iconHandle;

    public event Action? OpenRequested;
    public event Action? ScanStartupRequested;
    public event Action? ToggleGuardRequested;
    public event Action? ExitRequested;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public TrayIconHost(bool guardEnabled)
    {
        (_icon, _iconHandle) = CreateShieldIcon();

        var menu = new WinForms.ContextMenuStrip();
        var openItem = new WinForms.ToolStripMenuItem("Открыть CleanWin");
        openItem.Click += (_, _) => OpenRequested?.Invoke();

        var scanItem = new WinForms.ToolStripMenuItem("Проверить автозапуск сейчас");
        scanItem.Click += (_, _) => ScanStartupRequested?.Invoke();

        _guardMenuItem = new WinForms.ToolStripMenuItem("Страж автозагрузки")
        {
            Checked = guardEnabled,
            CheckOnClick = false
        };
        _guardMenuItem.Click += (_, _) => ToggleGuardRequested?.Invoke();

        var exitItem = new WinForms.ToolStripMenuItem("Выход");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(openItem);
        menu.Items.Add(scanItem);
        menu.Items.Add(_guardMenuItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new WinForms.NotifyIcon
        {
            Icon = _icon,
            Text = "CleanWin — Анти-реклама и страж автозагрузки",
            ContextMenuStrip = menu,
            Visible = false
        };

        _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
    }

    public void SetVisible(bool visible) => _notifyIcon.Visible = visible;

    public void UpdateGuardState(bool enabled) => _guardMenuItem.Checked = enabled;

    public void ShowBalloon(string title, string text, WinForms.ToolTipIcon icon = WinForms.ToolTipIcon.Info)
    {
        if (!_notifyIcon.Visible)
            _notifyIcon.Visible = true;
        _notifyIcon.ShowBalloonTip(5000, title, text, icon);
    }

    private static (Drawing.Icon Icon, IntPtr Handle) CreateShieldIcon()
    {
        using var bmp = new Drawing.Bitmap(32, 32);
        using (var g = Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);

            using var bgBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(255, 30, 58, 95));
            using var borderPen = new Drawing.Pen(Drawing.Color.FromArgb(255, 59, 130, 246), 2.2f);
            using var checkPen = new Drawing.Pen(Drawing.Color.FromArgb(255, 86, 211, 100), 3.0f)
            {
                StartCap = Drawing.Drawing2D.LineCap.Round,
                EndCap = Drawing.Drawing2D.LineCap.Round
            };

            var shield = new[]
            {
                new Drawing.Point(16, 3),
                new Drawing.Point(28, 7),
                new Drawing.Point(26, 20),
                new Drawing.Point(16, 29),
                new Drawing.Point(6, 20),
                new Drawing.Point(4, 7)
            };

            g.FillPolygon(bgBrush, shield);
            g.DrawPolygon(borderPen, shield);
            g.DrawLines(checkPen, [new Drawing.Point(10, 16), new Drawing.Point(14, 20), new Drawing.Point(22, 11)]);
        }

        IntPtr handle = bmp.GetHicon();
        var icon = Drawing.Icon.FromHandle(handle);
        return (icon, handle);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
        if (_iconHandle != IntPtr.Zero)
        {
            DestroyIcon(_iconHandle);
            _iconHandle = IntPtr.Zero;
        }
    }
}
