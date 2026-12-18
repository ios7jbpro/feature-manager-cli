# MSI Feature Manager CLI — Technical Documentation

This repository builds an Inno Setup installer that replaces the installed MSI Feature Manager desktop app with a rebuild of its own WPF application. The GUI is the decompiled Feature Manager application; the same binary and its console companion also expose the four User Scenario profiles directly in code instead of simulating mouse or keyboard input into the GUI.

The MSI Foundation Service, its pipe, WMI classes, drivers and helper files are not replaced. No direct EC, port-I/O, or WMI access was added to this project. Profile changes still go through MSI's own `Shift`, fan, silent/LED and registry methods, and only MSI Foundation Service applies them.

## Commands

```cmd
"C:\Program Files (x86)\Feature Manager\msi-profile.exe" list
"C:\Program Files (x86)\Feature Manager\msi-profile.exe" get
"C:\Program Files (x86)\Feature Manager\msi-profile.exe" set balanced
"C:\Program Files (x86)\Feature Manager\msi-profile.exe" set silent
"C:\Program Files (x86)\Feature Manager\msi-profile.exe" set performance
"C:\Program Files (x86)\Feature Manager\msi-profile.exe" set super-battery
```

The same entry point is available in the GUI executable:

```cmd
"C:\Program Files (x86)\Feature Manager\Feature_Manager.exe" --cli get
"C:\Program Files (x86)\Feature Manager\Feature_Manager.exe" --cli set silent
```

Use `msi-profile.exe` in cmd/PowerShell automation. It is a console-subsystem build compiled from the same source, so scripts wait for it normally and receive clean stdout/stderr. `Feature_Manager.exe` itself is a GUI-subsystem executable; its `--cli` mode works with redirected stdout (as used by scripts/process runners), but direct interactive PowerShell invocation may not wait for it.

| Name | Mode | Feature Manager button tag |
|---|---|---|
| `performance` | `1` | High Performance (`0`) |
| `balanced` | `2` | Balanced (`1`) |
| `silent` | `3` | Silent (`2`) |
| `super-battery` | `4` | Super Battery (`3`) |

`get` reads `User Scenario\Mode` through MSI's pipe client and prints the canonical name. `set` runs the same code as a radio-button click: it saves the new Mode, sets the same `ModeIndex` and `Scenario_Index`, starts the same one-second apply timer, and waits for that timer's apply method to finish. It then confirms the saved Mode and prints the canonical name.

Exit codes: **0** success, **1** service/apply/confirmation error, **2** invalid arguments. Profile completion means MSI's apply routine finished and the saved selection was confirmed; it is not a direct hardware read-back.

The CLI path does not create a window, tray icon, performance-monitor session, or message loop, and does not inject input. The normal, no-argument GUI launch keeps the original behavior: single-instance handling, MSI service delegation, tray icon, UI and startup apply timer. The GUI radio buttons and CLI both call the shared `SelectProfile(int tag)` method.

## Installer

The installer targets 64-bit Windows and installs on top of the existing MSI Feature Manager bundle in:

`C:\Program Files (x86)\Feature Manager`

It refuses to install unless the vendor `Feature_Manager.exe`, `MSIAPService.exe` and `NamedPipeClientLib.dll` are present in the selected directory. This is a replacement for the vendor desktop app, not a standalone Feature Manager distribution.

During installation it:

1. Stops the desktop `Feature_Manager.exe` process in the current desktop (using `taskkill`). The MSI Foundation Service is not restarted or changed.
2. Saves the original executable once to `C:\ProgramData\MsiProfileCli\Feature_Manager.original.exe`.
3. Copies the rebuilt `Feature_Manager.exe`, side-by-side .NET dependency DLLs, `msi-profile.exe` console build, and their config files into the vendor directory. Existing vendor helper files and `unins000.*` are left intact.
4. Stores its own uninstaller under `C:\ProgramData\MsiProfileCli\uninstall` so it does not collide with the vendor bundle's `unins000.*`.
5. Offers an optional post-install launch of Feature Manager as the original user.

On uninstall, the custom files are removed and the original signed `Feature_Manager.exe` backup is copied back. The vendor service and vendor files remain. The uninstaller is the custom uninstaller (not the vendor `unins000.exe`); uninstalling the vendor bundle separately is outside this installer's scope.

No PATH is modified automatically. Either invoke `msi-profile.exe` by full path or add `C:\Program Files (x86)\Feature Manager` to `PATH`.

## Build

Requirements: Windows 10/11, .NET SDK 8 or newer, Inno Setup 6.7.3 (installed for the current user or system-wide), and the vendor bundle in the repository's `feature manager\` directory.

> The public repository does not include the vendor `feature manager\` bundle or build outputs. To rebuild locally, copy the installed MSI Feature Manager folder (or at least its referenced DLLs) to `feature manager\` beside `custom-feature-manager\`.

```cmd
custom-feature-manager\build.cmd
```

This compiles two outputs from `custom-feature-manager/Feature_Manager.csproj` and the same source:

- `artifacts/gui/Feature_Manager.exe` — Windows GUI subsystem, with `--cli`.
- `artifacts/cli/msi-profile.exe` — console subsystem, same code.

It then compiles `installer/FeatureManagerCli.iss` and writes:

```text
custom-feature-manager/dist/MsiFeatureManagerCliSetup-1.0.0.exe
```

The rebuild uses the vendor reference DLLs from `feature manager\` at compile time and links them as `Private=false`; the installed bundle supplies `NamedPipeClientLib.dll`, `Newtonsoft.Json.dll`, `MSIWMIACPI2.dll`, `MSI_NB_*.dll`, `Microsoft.Expression.Drawing.dll`, etc. The generated .NET Framework `System.Resources.Extensions` dependency and its support DLLs are included by the installer.

### Decompiler rebuild fixes

The vendor binary was decompiled with `ilspycmd 11.2`. Three changes were needed to make the decompiled WPF project build again:

- The ComboBox templates referenced `SystemDropShadowChrome` using `PresentationFramework.Aero2`; the rebuilt XAML uses the Aero theme assembly and references it explicitly.
- One decompiler-emitted `Arc` had its default XML namespace switched to the Expression Drawing shapes namespace; it was restored to a normal prefixed element.
- The .NET Framework icon resource is compiled with `GenerateResourceUsePreserializedResources` and the `System.Resources.Extensions` package, which is why that DLL set is shipped.

## Verification performed

- Clean rebuild of the decompiled WPF app, then of the modified GUI and console targets from the same source.
- `msi-profile.exe --help`, `list`, invalid arguments and `get` from a staging directory: exit codes 0/0/2/0, canonical output and no pipe-client status noise on stdout.
- `Feature_Manager.exe --cli list/get/set invalid` with redirected output.
- `msi-profile.exe set silent` while Silent was already the saved profile: exactly one apply-timer pass completed (about 1.8 seconds including process startup) and the saved selection was confirmed.
- Installer staging test built with `/DTestMode` (skips stopping the real process, uses temp backup/uninstall directories): install copied the custom binary and backup, uninstall removed the custom files and restored the original vendor executable byte-for-byte; the vendor `unins000.*` remained intact.

The production installer was then run on the live installation with `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` as administrator. The installed `Feature_Manager.exe` matches the build hash, the backup at `C:\ProgramData\MsiProfileCli\Feature_Manager.original.exe` matches the vendor hash, the vendor `unins000.*` remain in place, and the MSI Foundation Service remains running. After installation:

- The normal GUI launch produced a visible, responding Feature Manager window and left one tray process running.
- Installed `msi-profile.exe set silent` (with Silent already the saved profile) completed with exit 0 and clean output in about 2 seconds; `get` returned `silent`.
- No live profile transition (for example Silent to Balanced) was performed, and the production uninstaller was not run live; uninstall/restore was tested in the staging installation. Hardware read-back and the visible XAML layout were not exhaustively compared with the vendor build.

## Repository layout

```text
README.md                         User-facing overview
DOCS.md                           This technical document
screenshot.png                    Screenshot used in the README
custom-feature-manager/           Rebuilt Feature Manager source
  Feature_Manager/                App, window and CLI integration
  installer/FeatureManagerCli.iss Inno Setup script
  Feature_Manager.csproj          .NET Framework/WPF project
  build.cmd / build.ps1           Reproducible build entry points
  artifacts/                      Local build output (not committed)
  dist/                           Local installer output (published as a release asset)
feature manager/                  Local vendor bundle (not committed)
```

## Limitations and notes

- The custom installer is unsigned. Windows SmartScreen or UAC may warn about it.
- The rebuilt GUI renders the decompiled XAML; core apply/profile behavior was verified, but the full visual layout was not exhaustively pixel-compared with the vendor build.
- Profile completion is based on MSI's software selection and successful completion of its apply routine, not a direct EC read-back.
- If you install a vendor Feature Manager update afterward, it may overwrite the custom executable; rerun the installer to restore the CLI build.
- The installer restores the most recent saved vendor backup on uninstall. Do not uninstall the vendor bundle separately while the custom installer is active.
