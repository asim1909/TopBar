# Contributing to TopBar

Start with an [issue](https://github.com/asim1909/TopBar/issues) for a large change. Describe the user problem, the expected interaction, and a small way to test it. For a fix, include the Windows build, display scale and reproduction steps. Keep private filenames, clipboard data and account details out of reports.

1. Fork the project and create a feature branch from **main**.
2. Follow the [build guide](README.md#build-from-source). Keep business logic independent of window events and dispose any new timers, event subscriptions and handles.
3. Add deterministic xUnit coverage. Run the Release build and tests before opening a pull request.
4. For UI changes, run the desktop check in an interactive Windows session. Move the pointer away from the top centre first and leave the desktop undisturbed for the short test.

```powershell
dotnet run --project tests/TopBar.DesktopChecks -c Release --no-build -- artifacts/views
```

The check can briefly take focus. It renders TopBar's own controls. Review outputs before sharing. Also test reduced motion, keyboard navigation, high scaling and tab clicks immediately beside the pill.

Explain what changed, which checks passed and any untested devices or integrations. Keep dependency updates separate when practical and commit the updated package locks. Never commit build products, secrets or personal settings.

Contributions are under the [MIT license](LICENSE). Treat other contributors with respect. Report security issues through GitHub's private vulnerability reporting feature if enabled. Keep sensitive details out of public issues.
