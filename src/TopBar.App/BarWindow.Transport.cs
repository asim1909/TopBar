using System.Windows;
using System.Windows.Automation;
using TopBar.Core;

namespace TopBar.App;

public partial class BarWindow
{
    private bool _keepPlayer;
    private Widget? _transportPage;

    private void UpdateTransport(Activity? leader)
    {
        var page = leader?.Page;
        bool active = page is Widget.Focus or Widget.Media or Widget.Sound;
        if (_motion.HasControls != active)
        {
            _motion.HasControls = active;
            _painted = null;
        }
        _transportPage = active ? page : null;
        Transport.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        CompactLayer.Width = active ? 258 : 204;
        if (!active || leader == null) return;

        Live.Visibility = Visibility.Collapsed;
        MiniTitle.Text = leader.Heading;
        MiniDetail.Text = leader.Detail;
        MiniProgress.Width = Math.Clamp(leader.Progress ?? 0, 0, 1) * 258;
        bool coffee = page == Widget.Focus && _focus.IsBreak;
        CoffeeCup.Visibility = coffee ? Visibility.Visible : Visibility.Collapsed;
        MiniCover.Background = page == Widget.Media && _media.Artwork is { } art
            ? new System.Windows.Media.ImageBrush(art) { Stretch = System.Windows.Media.Stretch.UniformToFill } : null;
        MiniGlyph.Text = coffee || MiniCover.Background != null ? "" : Icons[(int)leader.Page];

        switch (page)
        {
            case Widget.Focus:
                SetAction(MiniLeft, coffee ? "\uE72B" : "\uE71A", coffee ? "Return to focus" : "Stop and reset");
                SetAction(MiniPlay, _focus.TimerGlyph, _focus.ToggleLabel);
                if (_focus.IsPlaying)
                    SetAction(MiniRight, "\uE74F", $"Stop {_focus.SceneName}");
                else if (_media.HasSession && _navigation.ContainsKey(Widget.Media))
                    SetAction(MiniRight, _media.IsPlaying ? "\uE769" : "\uE768",
                        _media.IsPlaying ? "Pause music" : "Play music", _media.CanToggle);
                else
                    SetAction(MiniRight, "\uE7F6", "Choose focus music", _navigation.ContainsKey(Widget.Sound));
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
                _keepPlayer = true;
                _media.TransportCommand.Execute("Toggle");
                break;
        }
    }

    private void CompactRight(object sender, RoutedEventArgs e)
    {
        switch (_transportPage)
        {
            case Widget.Focus:
                if (_focus.IsPlaying) _focus.ToggleAudioCommand.Execute(null);
                else if (_media.HasSession && _navigation.ContainsKey(Widget.Media))
                    _media.TransportCommand.Execute("Toggle");
                else if (_navigation.ContainsKey(Widget.Sound))
                {
                    _bar.Open();
                    SelectPage(Widget.Sound);
                }
                break;
            case Widget.Media: _media.TransportCommand.Execute("Next"); break;
            case Widget.Sound: _focus.Scene = (_focus.Scene + 1) % 4; break;
        }
    }
}
