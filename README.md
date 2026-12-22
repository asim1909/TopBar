# TopBar

[![Windows build and tests](https://github.com/asim1909/TopBar/actions/workflows/windows.yml/badge.svg)](https://github.com/asim1909/TopBar/actions/workflows/windows.yml) · [MIT license](LICENSE) · [Contribute](CONTRIBUTING.md) · [Roadmap](ROADMAP.md)

TopBar is a native Windows 11 desktop bar. See what’s playing, pause a focus timer or pick up a file without switching windows.

<p align="center">
  <img src="docs/design/FocusCompact.png" width="290" alt="Compact focus timer with stop, pause and music controls">
  &nbsp;
  <img src="docs/design/CoffeeBreak.png" width="290" alt="Five-minute coffee break with a return-to-focus button">
</p>

Hover over the clock to see the date. Click to expand the bar, then use **Esc** or click outside to collapse it. Right-click to hide or quit. The tray icon brings the bar back.

**Public preview** · Windows 11 x64 · C# and WPF on .NET 10. The current build is unsigned. Windows Smart App Control can block it before the window opens. Keep Windows protections enabled and use a development environment that allows unsigned builds. A signed release is still pending.

## Play music from your apps

1. Start a track in Spotify, YouTube Music, Apple Music or another app or browser that shares playback with Windows.
2. Open **Media**. In **Auto** mode, TopBar follows active playback. Select the source button and choose a player to pin it, even when paused. Choose **Auto · Follow playback** to switch back.
3. Use the compact bar to pause, resume or skip tracks. During a focus session, the timer and music have separate controls. Click the song to open its player panel.

The app supplies the title, artist, artwork, timeline and available controls. A browser may identify itself instead of the site. If Windows has no media session for a tab, TopBar cannot control it. [Media setup and troubleshooting](docs/media.md)

## Focus and breaks

Start a 25-minute session or set a custom timer from 1 to 180 minutes. With reminders enabled, TopBar offers a five-minute coffee break and a fifteen-minute break after every fourth session. You choose when to start each interval.

<p align="center">
  <img src="docs/design/FocusTab.png" width="400" alt="Focus panel with break choices, countdown and reminders">
  <img src="docs/design/SoundTab.png" width="400" alt="Soundscapes panel with Study, Rain, Calm and Jazz">
</p>

**Soundscapes** generates Study, Rain, Calm and Jazz locally. Each scene has its own playback controls, independent of the timer and your music apps. [Timer and sound guide](docs/focus.md)

## More tools

| Panel | What you can do |
| --- | --- |
| Today | Check local time, the date and the current week. |
| [File shelf](docs/productivity.md#file-shelf) | Drop files from Explorer and drag them out to copy. Clearing the shelf leaves the originals in place. |
| [Clipboard](docs/productivity.md#clipboard) | Opt in for this session to pin and reuse copied text and images. History starts off on every launch. |
| Performance | Check CPU, memory, network activity and battery status where available. |
| [Quick controls](docs/media.md#devices) | Adjust output volume, mute the default communications microphone, change supported display brightness or open Windows device settings. |

In **Settings**, choose a display, position, size, theme and accent. Reorder panels, hide unused tools, reduce motion, configure a shortcut or enable launch at sign-in.

## Build from source

Use Windows 11 x64 with Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). In PowerShell, run

```powershell
git clone https://github.com/asim1909/TopBar.git
Set-Location TopBar
dotnet restore TopBar.sln --locked-mode
dotnet build TopBar.sln -c Release --no-restore
dotnet test TopBar.sln -c Release --no-build
dotnet run --project src/TopBar.App -c Release --no-build
```

The [Windows workflow](.github/workflows/windows.yml) also exercises the desktop UI. On pushes to main, it publishes a portable x64 build and checks startup, idle resource use, single-instance behavior and shutdown. The images above are renders of the WPF controls from the desktop checks.

## Privacy and contributions

TopBar requires no account and sends no telemetry. Playback details, shelf paths and optional clipboard history stay in memory. Preferences and error logs are local to your Windows profile. Avoid sharing private clipboard content, filenames or track details in issue reports.

See the [contribution guide](CONTRIBUTING.md) for desktop checks and pull requests. The [changelog](CHANGELOG.md) tracks changes to the preview. TopBar is available under the [MIT license](LICENSE) with [third-party notices](docs/licenses).
