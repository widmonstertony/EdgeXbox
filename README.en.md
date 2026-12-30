# EdgeXbox

[简体中文](README.md) · [Windows x64 release](https://github.com/widmonstertony/EdgeXbox/releases/latest) · [Issues](https://github.com/widmonstertony/EdgeXbox/issues)

Use one Bluetooth DualSense Edge as an Xbox 360 controller in XInput games, then let Stellar Blade use the Sony controller provided by PadSense. EdgeXbox switches back when the game exits.

| Mode | Controls |
| --- | --- |
| Desktop, Steam and XInput-compatible PC Game Pass games | Cross / Circle / Square / Triangle map to A / B / X / Y. Create or touchpad click is View. Options is Menu. Standard dual-motor rumble goes through PadSense. |
| Stellar Blade on Steam | The virtual Xbox controller disconnects. PadSense keeps the wireless haptics and adaptive-trigger path available to the game. Disable Steam Input for this title if it replaces native input. |
| Xbox Game Bar | Tap PS, navigate with the D-pad, confirm with Cross, go back with Circle, and tap PS to close. In Stellar Blade a short PS tap temporarily connects an Xbox companion. Navigation is forwarded only while Windows reports input redirection to Game Bar. |

## Install on another PC

1. Use Windows 11 x64 with [.NET Framework 4.8 or later](https://dotnet.microsoft.com/download/dotnet-framework) and Xbox Game Bar. Allow your controller to open Game Bar in Windows gaming settings.
2. Install [PadSense CE](https://github.com/PadSense/PadSense-CE/releases), [HidHide](https://github.com/nefarius/Nefarius.Drivers.HidHide/releases) and [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases) from their publishers. Skip components already installed by PadSense. Use default locations and follow any driver reboot prompts. ViGEmBus has reached [end of life](https://docs.nefarius.at/projects/ViGEm/End-of-Life/).
3. Pair one DualSense Edge over Bluetooth on the new PC. Choose a free pairing slot to keep existing devices. Disconnect USB. Start PadSense, verify the bridge and configure it to run at login. Close other controller mappers.
4. Download **EdgeXbox-v0.1.0-windows-x64.zip** from Releases. Compare its SHA-256 with SHA256SUMS.txt using Get-FileHash. The build is unsigned. Inspect the source and follow your device policies. Extract the whole archive.
5. Run **Check.cmd** for a read-only check, then **Install.cmd** as your normal Windows user. Setup checks both input paths and creates two login shortcuts. Look for Edge Xbox in the tray. The tray menu is in Chinese.

Requires one Bluetooth Edge and one USBIP Edge under the usbip2_ude controller. Standard DualSense, wired-only devices, multiple Edge controllers, other buses, ARM and macOS are unsupported. Ambiguous detection stops setup. Never copy pairing keys or device IDs from another computer.

## Operation and removal

- In the tray, 自动 selects automatic mode. 保持索尼原生模式 disables all Xbox mapping, including PS. 退出 exits the mapper until next login. Keep using the controller’s usual pairing-slot shortcuts for host switching.
- The mapper checks Steam app 3489700 and game processes. Restart games that cached a previous controller. Tap PS briefly for the overlay.
- Setup uses %LOCALAPPDATA%\EdgeXboxPortable. It stores device IDs locally, registers both helpers with HidHide and adds two current-user startup shortcuts. Only the virtual Sony interface is additionally hidden during Xbox mode. The mapper restores visibility on exit. It does not toggle global cloaking, edit game files or upload controller data.
- Run **Remove.cmd** before uninstalling HidHide. It stops the helpers and removes portable files, startup entries and newly added allow-list entries. Local logs, drivers, pairing and PadSense remain. Remove and reinstall after re-pairing if IDs change. Keep devices.txt and unredacted logs out of public issues.

## How it works and what was tested

The mapper reads Bluetooth HID reports and sends XInput through ViGEmBus. When [Game Bar redirects input](https://learn.microsoft.com/uwp/api/windows.gaming.ui.gamebar.isinputredirected) and streaming pauses, current reports with CRC and timestamp checks keep navigation alive. Normal streaming resumes when fresh reports return. Very short presses between samples may be missed. See the [related DS4Windows investigation](https://github.com/Pav-Osmolski/DS4Windows/issues/107). EdgeReconnect checks the virtual sensor clock after host changes and attempts recovery only after repeated stale readings.

Experimental. PS open, D-pad navigation and PS close were confirmed on the development machine with the original mapper. Automatic switching was exercised using a process fixture. The portable build passed compilation, mapping tests and device detection. A clean install on another physical PC and in-game Game Bar behavior in Stellar Blade remain unverified. No game mods, pairing data, drivers or PadSense binaries are bundled. Check each game’s rules before using input emulation. Xbox-specific hardware features and firmware management are outside this project.

To build, run **.\Build.ps1** with Windows x64 PowerShell. It verifies a pinned NuGet download. Use -Package for a local copy of the same nupkg. Run Check.cmd after building. See [third-party notices](THIRD-PARTY.md).
