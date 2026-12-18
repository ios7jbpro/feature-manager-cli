# MSI Feature Manager CLI

![Switching MSI power profiles with msi-profile.exe next to Feature Manager](screenshot.png)

Change MSI laptop power profiles from PowerShell, cmd, scripts, or Task Scheduler while keeping the normal Feature Manager app. The GUI looks and behaves as before; the new command-line entry point calls the same code as its User Scenario buttons — no clicking, no focus stealing, and no simulated keystrokes.

## What you get

- `msi-profile.exe` — a synchronous console command for automation.
- `Feature_Manager.exe` — the familiar Feature Manager window and tray app, with an additional `--cli` mode.
- An Inno Setup installer that backs up the original Feature Manager executable and restores it when uninstalled.
- No direct EC, port-I/O, or custom driver access. MSI Foundation Service and all MSI helpers stay in place.

Supported profiles:

| Command name | MSI Software label |
|---|---|
| `performance` | High Performance |
| `balanced` | Balanced |
| `silent` | Silent |
| `super-battery` | Super Battery |

## Install

1. Download **MsiFeatureManagerCliSetup-1.0.0.exe** from the [latest release](https://github.com/ios7jbpro/feature-manager-cli/releases/latest).
2. Run it as administrator on a laptop that already has MSI Feature Manager installed.
3. The installer briefly stops Feature Manager, replaces its desktop executable, and leaves the MSI service and vendor helper files untouched.

The installer targets 64-bit Windows 10/11 and was built and tested against **Feature Manager 1.0.2504.2101** on an MSI Crosshair 17 B12UGZ. It refuses to install if the existing MSI Feature Manager files are not present.

## Use it

Open a new PowerShell or cmd window in the Feature Manager folder (or use the full path):

```powershell
cd 'C:\Program Files (x86)\Feature Manager'

.\msi-profile.exe list
.\msi-profile.exe get
.\msi-profile.exe set performance
.\msi-profile.exe set balanced
.\msi-profile.exe set silent
.\msi-profile.exe set super-battery
```

`get` prints the profile currently saved by MSI software. `set` activates the same profile transition as clicking the corresponding button, waits for MSI's apply routine to finish, and prints the canonical profile name.

Exit codes: **0** success, **1** service/apply/confirmation error, **2** invalid arguments.

For scripts:

```cmd
"C:\Program Files (x86)\Feature Manager\msi-profile.exe" set balanced
if errorlevel 1 exit /b %errorlevel%
```

The Feature Manager executable itself also accepts commands:

```cmd
"C:\Program Files (x86)\Feature Manager\Feature_Manager.exe" --cli get
"C:\Program Files (x86)\Feature Manager\Feature_Manager.exe" --cli set silent
```

Use `msi-profile.exe` for synchronous console output in PowerShell/cmd. `Feature_Manager.exe` is a GUI-subsystem executable, so its `--cli` mode is best used with redirected stdout or from a process runner.

## Uninstall / restore

Uninstall **MSI Feature Manager CLI** from Windows Settings → Installed apps. The custom files are removed and the original signed `Feature_Manager.exe` is restored from its backup. The MSI Foundation Service and vendor files are left in place. See [DOCS.md](DOCS.md#installer) for paths and details.

## More information

Technical internals, installation behavior, build instructions, verification notes, and limitations are in [DOCS.md](DOCS.md).

---

This is an independent reverse-engineering project and is not affiliated with or endorsed by MSI. MSI and Feature Manager are trademarks of Micro-Star International.
