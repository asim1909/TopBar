# Windows installer

This draft packaging script has not yet been validated on a clean Windows installation. It uses Inno Setup 6.3 or later to package a self-contained Windows x64 publish for Windows 11. Build from the repository root in PowerShell with the .NET 10 SDK and [Inno Setup](https://jrsoftware.org/isinfo.php) on the executable search path.

```powershell
dotnet restore TopBar.sln --locked-mode
dotnet build TopBar.sln -c Release --no-restore
dotnet test TopBar.sln -c Release --no-build
dotnet publish src/TopBar.App -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:RestorePackagesWithLockFile=false -p:NuGetLockFilePath=obj/portable.lock.json `
    -p:DebugType=None -o artifacts/win-x64
iscc.exe installer\TopBar.iss
```

Stop if any command reports an error. The compiler reads the executable, icon, root license and third-party notices. It writes `artifacts\setup\TopBar-Setup.exe`. For another version, update `Directory.Build.props` and the default version in the script, or supply a matching override such as `iscc.exe /DTopBarVersion=0.2.0 installer\TopBar.iss`.

## Installation and removal

Run setup under the intended Windows account. The default location is `%LOCALAPPDATA%\Programs\TopBar`. Setup adds a Start menu shortcut and offers an optional desktop shortcut. It requires no elevation, creates no service and leaves startup opt-in to the application.

Quit TopBar from its tray or bar menu before upgrading or uninstalling. To remove the installation, open **Settings → Apps → Installed apps → TopBar → Uninstall**. The uninstaller removes its own files and shortcuts. It removes the per-user launch entry only when that entry points to its own installed executable. Local preferences and error logs in `%LOCALAPPDATA%\TopBar` remain available for a future install.

## Release checks

The script does not sign builds. Unsigned development binaries may be blocked by Windows Application Control. Keep protections enabled. Before distributing a release, verify trusted signatures on the executable and setup package and test clean install, upgrade, launch, exit and uninstall with a standard account on a clean Windows 11 machine. Check both optional shortcut choices and startup cleanup. A successful package compile alone does not establish production readiness.
