using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Threading;
using TopBar.Core;

namespace TopBar.App;

public partial class BarWindow
{
    private bool _keepPlayer;
    private Widget? _transportPage;
    private Widget? _companionPage;
    private readonly DispatcherTimer _resumeTimeout = new() { Interval = TimeSpan.FromSeconds(30) };

    private bool ShowDesktopMusic => _navigation.ContainsKey(Widget.Media) && _media.HasSession &&
        (_media.IsPlaying || _keepPlayer);
    private string SongName => string.IsNullOrWhiteSpace(_media.Title) ? _media.Player : _media.Title;
    private string SongByline => !_media.IsPlaying ? $"Paused · {_media.Player}" :
        string.IsNullOrWhiteSpace(_media.Artist) ? _media.Player : $"{_media.Artist} · {_media.Player}";

    private void OpenCompanion(object sender, RoutedEventArgs e)
    {
        if (_companionPage is not { } page) return;
        _bar.Open();
        SelectPage(page);
    }

    private void TogglePlayer()
    {
        if (!_media.CanToggle || !_media.TransportCommand.CanExecute("Toggle")) return;
        _keepPlayer = true;
        _resumeTimeout.Stop();
        _resumeTimeout.Start();
        _media.TransportCommand.Execute("Toggle");
    }

    private static void SetCover(System.Windows.Controls.Border target, ImageSource? image)
    {
        if (target.Background is ImageBrush current && current.ImageSource == image) return;
        target.Background = image == null ? null : new ImageBrush(image) { Stretch = Stretch.UniformToFill };
    }

    private void UpdateTransport(Activity? leader)
    {
        var page = leader?.Page;
        bool active = page is Widget.Focus or Widget.Media or Widget.Sound;
        _companionPage = page != Widget.Focus ? null :
            ShowDesktopMusic ? Widget.Media :
            _focus.IsPlaying && _navigation.ContainsKey(Widget.Sound) ? Widget.Sound : null;
        var combined = _companionPage.HasValue;
        var width = combined ? 416 : active ? 290 : 236;
        if (_motion.CompactWidth != width)
        {
            _motion.CompactWidth = width;
            _painted = null;
        }
        _transportPage = active ? page : null;
        Transport.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        Companion.Visibility = combined ? Visibility.Visible : Visibility.Collapsed;
        CompactLayer.Width = width - 32;
        if (combined)
        {
            bool external = _companionPage == Widget.Media;
            CompanionTitle.Text = external ? SongName : _focus.SceneName;
            CompanionSource.Text = external ? SongByline : "Focus sounds";
            var label = $"{CompanionTitle.Text} — {CompanionSource.Text}";
            Companion.ToolTip = label;
            AutomationProperties.SetName(Companion, $"Open {label}");
            SetCover(CompanionCover, external ? _media.Artwork : null);
        }
        else
        {
            CompanionCover.Background = null;
            CompanionTitle.Text = CompanionSource.Text = "";
            Companion.ToolTip = null;
            AutomationProperties.SetName(Companion, "");
        }
        if (!active || leader == null)
        {
            MiniCover.Background = null;
            MiniTitle.Text = MiniDetail.Text = "";
            return;
        }

        Live.Visibility = Visibility.Collapsed;
        MiniTitle.Text = leader.Heading;
        MiniDetail.Text = leader.Detail;
        MiniProgress.Width = Math.Clamp(leader.Progress ?? 0, 0, 1) * CompactLayer.Width;
        bool coffee = page == Widget.Focus && _focus.IsBreak;
        CoffeeCup.Visibility = coffee ? Visibility.Visible : Visibility.Collapsed;
        SetCover(MiniCover, page == Widget.Media ? _media.Artwork : null);
        MiniGlyph.Text = coffee || MiniCover.Background != null ? "" : Icons[(int)leader.Page];

        switch (page)
        {
            case Widget.Focus:
                SetAction(MiniLeft, coffee ? "\uE72B" : "\uE71A", coffee ? "Return to focus" : "Stop and reset");
                SetAction(MiniPlay, _focus.TimerGlyph, _focus.ToggleLabel);
                if (_companionPage == Widget.Media)
                    SetAction(MiniRight, _media.IsPlaying ? "\uE769" : "\uE768",
                        (_media.IsPlaying ? "Pause " : "Play ") + SongName, _media.CanToggle);
                else if (_companionPage == Widget.Sound)
                    SetAction(MiniRight, "\uE71A", $"Stop {_focus.SceneName}");
                else
                    SetAction(MiniRight, "\uE7F6", "Open music", _navigation.ContainsKey(Widget.Media) || _navigation.ContainsKey(Widget.Sound));
                break;
            case Widget.Media:
                SetAction(MiniLeft, "\uE892", "Previous track", _media.CanGoBack);
                SetAction(MiniPlay, _media.IsPlaying ? "\uE769" : "\uE768",
                    _media.IsPlaying ? "Pause" : "Play", _media.CanToggle);
                SetAction(MiniRight, "\uE893", "Next track", _media.CanSkip);
                break;
            case Widget.Sound:
                SetAction(MiniLeft, "\uE892", "Previous sound");
                SetAction(MiniPlay, "\uE71A", "Stop sound");
                SetAction(MiniRight, "\uE893", "Next sound");
                break;
        }
    }

    private static void SetAction(FeedbackButton button, string glyph, string title, bool enabled = true)
    {
        button.Content = glyph;
        button.IsEnabled = enabled;
        button.Opacity = enabled ? 1 : .36;
        button.ToolTip = title;
        AutomationProperties.SetName(button, title);
    }

    private void CompactLeft(object sender, RoutedEventArgs e)
    {
        switch (_transportPage)
        {
            case Widget.Focus:
                if (_focus.IsBreak) _focus.BackToFocusCommand.Execute(null);
                else _focus.ResetCommand.Execute(null);
                break;
            case Widget.Media: _media.TransportCommand.Execute("Previous"); break;
            case Widget.Sound: _focus.Scene = (_focus.Scene + 3) % 4; break;
        }
    }

    private void CompactToggle(object sender, RoutedEventArgs e)
    {
        switch (_transportPage)
        {
            case Widget.Focus: _focus.ToggleTimerCommand.Execute(null); break;
            case Widget.Sound: _focus.ToggleAudioCommand.Execute(null); break;
            case Widget.Media:
                TogglePlayer();
                break;
        }
    }

    private void CompactRight(object sender, RoutedEventArgs e)
    {
        switch (_transportPage)
        {
            case Widget.Focus:
                if (_companionPage == Widget.Media) TogglePlayer();
                else if (_companionPage == Widget.Sound) _focus.ToggleAudioCommand.Execute(null);
                else
                {
                    _bar.Open();
                    SelectPage(_navigation.ContainsKey(Widget.Media) ? Widget.Media : Widget.Sound);
                }
                break;
            case Widget.Media: _media.TransportCommand.Execute("Next"); break;
            case Widget.Sound: _focus.Scene = (_focus.Scene + 1) % 4; break;
        }
    }
}
