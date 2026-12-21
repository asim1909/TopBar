using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TopBar.Infrastructure;

/// <summary>Owned by the WPF dispatcher thread, which also pumps the tray's Windows messages.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly Icon _icon = LoadIcon();
    private readonly NotifyIcon _tray = new();
    private readonly ContextMenuStrip _menu = new()
    {
        RenderMode = ToolStripRenderMode.System,
        ShowImageMargin = false
    };
    private readonly ToolStripMenuItem _toggle = new();
    private readonly ToolStripMenuItem _hide = new("&Hide to tray");
    private bool _expanded;
    private bool _disposed;

    public TrayIcon(Action open, Action collapse, Action hide, Action exit, Action settings)
    {
        _toggle.Click += (_, _) => (_expanded ? collapse : open)();
        _hide.Click += (_, _) => hide();
        _menu.Items.Add(_toggle);
        _menu.Items.Add(_hide);
        _menu.Items.Add("&Settings", null, (_, _) => settings());
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("E&xit TopBar", null, (_, _) => exit());

        _tray.Icon = _icon;
        _tray.ContextMenuStrip = _menu;
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                open();
        };
        Update(visible: true, expanded: false);
        _tray.Visible = true;
    }

    private bool _enabled = true;
    private bool _hidden;

    public void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        _tray.Visible = _enabled || _hidden;
    }

    public void Update(bool visible, bool expanded)
    {
        if (_disposed) return;

        _expanded = visible && expanded;
        _hidden = !visible;
        _tray.Visible = _enabled || _hidden;
        _toggle.Text = !visible ? "&Show TopBar" : _expanded ? "&Collapse" : "&Open TopBar";
        _hide.Available = visible;
        _tray.Text = "TopBar • Click to open";
    }

    private static Icon LoadIcon()
    {
        var path = Environment.ProcessPath;
        if (path is null || Path.GetFileName(path).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            path = Path.Combine(AppContext.BaseDirectory, "TopBar.exe");

        try
        {
            if (Icon.ExtractIcon(path, 0, smallIcon: true) is { } icon)
                return icon;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A DLL-only launch may have no app host. Keep the tray exit control reachable.
        }
        return (Icon)SystemIcons.Application.Clone();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _tray.Visible = false;
        _tray.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }
}
