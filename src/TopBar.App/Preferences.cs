using System.IO;
using System.Text.Json;
using TopBar.Core;
using TopBar.Infrastructure;

namespace TopBar.App;

public sealed record Preferences
{
    public string Theme { get; set; } = "Dark";
    public bool RunAtLogin { get; set; }
    public bool ShowTray { get; set; } = true;
    public bool AutoHide { get; set; }
    public bool HideFullscreen { get; set; } = true;
    public bool ReduceMotion { get; set; }
    public bool UseAccent { get; set; }
    public bool SavePreferences { get; set; } = true;
    public bool BreakReminders { get; set; } = true;
    public double Opacity { get; set; } = 1;
    public double Scale { get; set; } = 1;
    public double Speed { get; set; } = 1;
    public int Radius { get; set; } = 26;
    public string Display { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; } = 8;
    public string Shortcut { get; set; } = "";
    public int RefreshSeconds { get; set; } = 2;
    public List<Widget> Order { get; set; } = Enum.GetValues<Widget>().ToList();
    public List<Widget> Disabled { get; set; } = [];

    public Preferences Copy() => this with { Order = [.. Order], Disabled = [.. Disabled] };

    public void Validate()
    {
        Order = (Order ?? []).Concat(Enum.GetValues<Widget>()).Where(Enum.IsDefined).Distinct().ToList();
        Disabled = (Disabled ?? []).Where(w => w != Widget.Today && Enum.IsDefined(w)).Distinct().ToList();
        Scale = Math.Clamp(Scale, .8, 1.4);
        Opacity = Math.Clamp(Opacity, .75, 1);
        Speed = Math.Clamp(Speed, .5, 2);
        Radius = Math.Clamp(Radius, 14, 32);
        RefreshSeconds = Math.Clamp(RefreshSeconds, 1, 10);
        X = Math.Clamp(X, -1200, 1200);
        Y = Math.Clamp(Y, 0, 600);
        Display ??= "";
        Shortcut = Shortcut?.ToUpperInvariant() ?? "";
        if (Shortcut.Length != 1 || !char.IsAsciiLetterUpper(Shortcut[0])) Shortcut = "";
        if (AutoHide && Shortcut.Length == 0) ShowTray = true;
    }

    private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "TopBar", "preferences.json");

    public static Preferences Load()
    {
        var settings = new Preferences();
        try
        {
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length <= 32768)
                settings = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FilePath)) ?? settings;
            settings.RunAtLogin = Desktop.StartsAtLogin;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            LocalLog.Error("load-preferences", e);
        }
        settings.Validate();
        return settings;
    }

    public void Save()
    {
        if (!SavePreferences)
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(this));
        File.Move(FilePath + ".tmp", FilePath, overwrite: true);
    }
}
