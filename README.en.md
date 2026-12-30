# EdgeXbox

[简体中文](README.md) · [Windows x64 release](https://github.com/widmonstertony/EdgeXbox/releases/latest) · [Issues](https://github.com/widmonstertony/EdgeXbox/issues)

Use one Bluetooth DualSense Edge as an Xbox 360 controller in XInput games, then let Stellar Blade use the Sony controller provided by PadSense. EdgeXbox switches back when the game exits.

| Mode | Controls |
| --- | --- |
| Desktop, Steam and XInput-compatible PC Game Pass games | Cross / Circle / Square / Triangle map to A / B / X / Y. Create or touchpad click is View. Options is Menu. Standard dual-motor rumble goes through PadSense. |
| Stellar Blade on Steam | The virtual Xbox controller disconnects. PadSense keeps the wireless haptics and adaptive-trigger path available to the game. Disable Steam Input for this title if it replaces native input. |
| Xbox Game Bar | Tap PS, navigate with the D-pad, confirm with Cross, go back with Circle, and tap PS to close. In Stellar Blade a short PS tap temporarily connects an Xbox companion. Navigation is forwarded only while Windows reports input redirection to Game Bar. |

## One-click Windows setup

**[Download EdgeXbox-Setup.exe](https://github.com/widmonstertony/EdgeXbox/releases/download/v0.2.0/EdgeXbox-Setup.exe)** · [Checksums](https://github.com/widmonstertony/EdgeXbox/releases/download/v0.2.0/SHA256SUMS.txt)

1. On Windows 11 x64, open the single EXE as your normal user, review the detected components and terms, and select **Install**. No separate driver downloads, extraction or PowerShell commands are needed.
2. Verify each Windows elevation prompt for missing packages. If a driver needs a restart, save your work and restart Windows yourself. Setup resumes at the next sign-in.
3. Disconnect USB and turn on the controller. To pair for the first time, select **Bluetooth settings** on the waiting screen and use a free pairing slot. Setup continues automatically when the bridge is ready. Look for Edge Xbox in the tray. If waiting times out, pair the controller and reopen setup.

Uses built-in Windows PowerShell 5.1 and .NET Framework 4.8. Compare the SHA-256 with Get-FileHash. EdgeXbox and PadSense installers are unsigned. Follow your device policies. Install Xbox Game Bar and allow controller activation if you need the overlay.

| Dependency | When missing |
| --- | --- |
| [PadSense CE 0.3.2](https://github.com/PadSense/PadSense-CE/releases/tag/v0.3.2) | Its installer supplies USBIP, HidHide and the VC++ runtime. Setup launches PadSense and ensures login startup after configuration. Read the [personal, noncommercial license](https://github.com/PadSense/PadSense-CE/blob/main/LICENSE.md). |
| [HidHide 1.5.230](https://github.com/nefarius/HidHide/releases/tag/v1.5.230.0) | Setup rechecks the driver and CLI after PadSense. Only a missing component is installed separately. PadSense hides the physical controller and the mapper registers its two helpers. |
| [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0) | Setup checks the driver service and installs it if missing. This driver has reached [end of life](https://docs.nefarius.at/projects/ViGEm/End-of-Life/). |

Each vendor installer comes directly from its publisher on GitHub and is checked against a pinned SHA-256 before launch. A hash mismatch or denied UAC prompt stops setup. No forced restart or persistent execution policy change. PadSense may update older bundled drivers. Conflicting versions, custom locations or damaged installations can require manual attention. Existing v0.1.0 users can keep their mapper.

Requires one Bluetooth DualSense Edge, default install paths and the usbip2_ude virtual bus. Standard DualSense, USB-only, multiple controllers, other buses, ARM and macOS are unsupported. Never migrate device IDs, registry entries or pairing keys.

## Operation and removal

- In the tray, 自动 selects automatic mode. 保持索尼原生模式 disables all Xbox mapping, including PS. 退出 exits the mapper until next login. Keep using the controller’s usual pairing-slot shortcuts for host switching.
- The mapper checks Steam app 3489700 and game processes. Restart games that cached a previous controller. Tap PS briefly for the overlay.
- Setup uses %LOCALAPPDATA%\EdgeXboxPortable. It stores device IDs locally, registers both helpers with HidHide and adds two current-user startup shortcuts. Only the virtual Sony interface is additionally hidden during Xbox mode. The mapper restores visibility on exit. It does not toggle global cloaking, edit game files or upload controller data.
- Reopen setup and choose **Remove** before uninstalling HidHide. It stops the helpers and removes portable files, startup entries and newly added allow-list entries. Local logs, drivers, pairing and PadSense remain. Remove and reinstall after re-pairing if IDs change. Keep devices.txt and unredacted logs out of public issues.

## How it works and what was tested

The mapper reads Bluetooth HID reports and sends XInput through ViGEmBus. When [Game Bar redirects input](https://learn.microsoft.com/uwp/api/windows.gaming.ui.gamebar.isinputredirected) and streaming pauses, current reports with CRC and timestamp checks keep navigation alive. Normal streaming resumes when fresh reports return. Very short presses between samples may be missed. See the [related DS4Windows investigation](https://github.com/Pav-Osmolski/DS4Windows/issues/107). EdgeReconnect checks the virtual sensor clock after host changes and attempts recovery only after repeated stale readings.

Experimental. PS open, D-pad navigation and PS close were confirmed on the development machine with the original mapper. Automatic switching was exercised using a process fixture. The portable build passed compilation, mapping tests and device detection. All three downloads were verified and 16 dependency combinations simulated. A clean driver install on another physical PC and in-game Game Bar behavior in Stellar Blade remain unverified. No game mods, pairing data, drivers or PadSense binaries are bundled. Check each game’s rules before using input emulation. Xbox-specific hardware features and firmware management are outside this project.

To build, run **.\Build.ps1** with Windows x64 PowerShell. It verifies a pinned NuGet download. Use -Package for a local copy of the same nupkg. Run bin\EdgeXbox-Setup.exe after building. Optional modes include --check for read-only checks, --self-test for offline tests and --verify-downloads for verification without running any vendor installer. See [third-party notices](THIRD-PARTY.md).
