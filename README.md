# TopBar

**Stay in flow.** A native Windows 11 desktop bar for quick glances and focused work.

[![Windows](https://github.com/asim1909/TopBar/actions/workflows/windows.yml/badge.svg)](https://github.com/asim1909/TopBar/actions/workflows/windows.yml) · [MIT](LICENSE) · [Contributing](CONTRIBUTING.md)

TopBar sits above your workspace. Hover to check the date without switching windows. Click to expand the week, then press **Esc** or click outside to return to work. Right-click the bar to hide it or quit. Use the notification area to bring it back.

### First design study

<img src="docs/design/Idle.png" width="144" alt="TopBar at rest"> &nbsp; <img src="docs/design/Compact.png" width="236" alt="The compact date preview">

<img src="docs/design/Expanded.png" width="408" alt="Expanded time and calendar concept">

Static WPF layout studies. [Read the design and research plan](docs/product-notes.md).

## Build from source

Use Windows 11, Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Run in PowerShell.

```powershell
git clone https://github.com/asim1909/TopBar.git
Set-Location TopBar
dotnet restore TopBar.sln --locked-mode
dotnet build TopBar.sln -c Release --no-restore
dotnet test TopBar.sln -c Release --no-build
dotnet run --project src/TopBar.App -c Release --no-build
```

Development builds are unsigned. Windows Application Control may prevent them from starting. Use a development PC or isolated VM that permits local builds. Keep device security protections enabled.

## Project status

Early preview. The first milestone covers the overlay, transitions, clock, week and tray. Focus sessions, local audio and playback controls are in development. No production release has been signed. The desktop check needs an interactive Windows session.

[Contributions](CONTRIBUTING.md) are welcome. TopBar is licensed under the [MIT License](LICENSE). See [third-party notices](docs/licenses).
