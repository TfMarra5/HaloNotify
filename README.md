# HaloNotify

Animated notification overlays for Windows 11 x64. Built with C# and WPF. MIT licensed, experimental v0.5.

Choose top center or top right on the primary display, a selected display or the display under the pointer. Combine Dark, Light or Auto (Windows app theme) with Compact, Wide or Automatic width, three durations and expand, fade or no motion. Hover to pause the timer and reveal the close hint. Right-click or select the close hint to dismiss. Left-click a live banner to ask Windows to activate its source app. Some apps cannot be activated this way. It does not navigate to a particular message. Right-click the tray ring to connect, disconnect, change any style option or preview a banner. Automatic width measures the text, expands up to 620 device-independent pixels and wraps long messages.

![Expand animation with a demo message](docs/screenshots/expand.gif)

## Everyday controls

- **Connection** shows the current listener state. A green tray dot indicates a connection. Right-click the tray icon and use **Muted apps** to mute the most recent sender or unmute a stored app.
- **Private mode** hides message text on HaloNotify banners. It does not change Windows notifications or screen-sharing settings.
- **Start at sign-in**, **Open in tray** and **Auto-connect** are independent. Enable all three after granting access for a quiet sign-in. Double-click the tray icon or launch again to reopen settings.
- **Pause for full-screen apps and presentations** uses the Windows shell's busy, full-screen and presentation states. During a pause HaloNotify skips banners instead of replaying them later. Detection depends on the foreground app.
- **Preview** uses an illustration for glass in the settings window. Changing a style previews it automatically when settings are active. An incoming live banner takes precedence.

## Screenshots

![Two-column settings and preview on wide displays](docs/screenshots/wide.png)

| Settings | Notification previews |
| :---: | :---: |
| <img src="docs/screenshots/settings.png" width="330" alt="HaloNotify settings with the top center position and Expand animation selected"> | **Dark / Compact**<br><br><img src="docs/screenshots/midnight.png" width="356" alt="Dark compact notification with a blue gradient ring"><br><br>**Light / Wide**<br><br><img src="docs/screenshots/pearl.png" width="460" alt="Light wide notification with a blue gradient ring"> |

Both banners use the built-in preview message. Try them without granting notification access.

## Tray shortcuts and sound

<img src="docs/screenshots/tray.png" width="208" alt="Dark HaloNotify tray menu with quick settings">

Choose Soft ping, Bubble, Crystal, Low tap, Breeze or Muted under **Sound** in the tray or settings. Each banner and manual preview plays a short locally generated tone by default. Windows sounds are separate and may also play. Mute HaloNotify if you prefer the original app sounds.

## Run a preview

Install the .NET 10 SDK and Windows 11 SDK (tested with 10.0.26100.0). The build uses the Windows .NET Framework 4.8 runtime assemblies and Roslyn directly. No NuGet downloads.

From PowerShell in this directory:

```powershell
.\build.ps1
.\bin\HaloNotify.exe
```

Select **Preview notification**. Closing Settings hides the app in the system tray. Choose **Exit** before rebuilding or registering.

## Connect live notifications (developer setup)

1. Use a Windows 11 development machine with Developer Mode enabled for loose package registration. The .NET 10 SDK and Windows 11 SDK are required for installation.
2. Double-click **Install.cmd** in the project folder. It calls Windows PowerShell 5.1 for setup. This builds, registers and launches the app for the current user. It does not change Developer Mode or execution policy.
3. Select **Connect** and review the Windows consent prompt. Wait a few seconds and run `.\install.ps1 -TestNotification`. This submits a silent Windows toast with a timestamp and suppresses its native popup. Check Win+N for the timestamp and look for the matching HaloNotify banner at the top. A submission message alone does not confirm delivery. If access was denied, check Windows notification access privacy settings.
4. Open **HaloNotify** from Start whenever you want. Setup copies the app to `%LOCALAPPDATA%\HaloNotify\App\0.5.0.0`. Keep that folder in place. **Start at sign-in** controls launch. **Auto-connect** separately remembers your choice to listen if permission is still granted. Disconnect turns off reconnect. To remove the registration, exit and run `Get-AppxPackage -Name TfMarra5.HaloNotify | Remove-AppxPackage`.

## Updates

Choose **Check for updates** in Settings or the tray menu. This tries the raw GitHub URL and falls back to the GitHub contents API. It compares the local package version with the manifest on the main branch. Commits without a version bump do not trigger alerts. A newer version offers to open this page. No code is downloaded or run by the checker.

To update, exit from the tray, get the latest source with `git pull --ff-only` in a clean clone or extract a fresh [source ZIP](https://github.com/TfMarra5/HaloNotify/archive/refs/heads/main.zip), then double-click **Install.cmd** from the updated source folder. Keep the registered folder in place.

## Privacy and limitations

Notification access exposes potentially private messages. The app reads Notification Center locally every second, ignores the initial history and queues newly observed notifications in time order. Notifications that disappear between checks can be missed. The queue stays in memory and clears on disconnect. The app saves named style and consent preferences, plus muted app names and IDs. Older numbered settings are read on upgrade. No telemetry. Manual update checks request the public manifest from GitHub with the app version in the user agent. Notification content stays local. Disconnect before screen sharing, as the overlay can show messages even during Do Not Disturb.

Windows banners remain active. Use **Manage duplicate banners in Windows** to open notification settings. To avoid duplicates, disable banners for individual apps in Windows Settings while keeping Notification Center delivery enabled. Restore those settings if you stop using HaloNotify. Native action buttons remain in Notification Center. Choose **Surface > Frosted glass** to opt into a still blur. With consent, the app reads the rectangle behind each new banner once, blurs the pixels in memory and clips the result to the rounded card. The background stays frozen while the banner is open. No screen data is saved or transmitted. Selecting **Translucent** turns off this feature. High contrast mode also skips it.

## Smoke test

With HaloNotify closed, run `(Start-Process .\bin\HaloNotify.exe -ArgumentList --test -Wait -PassThru).ExitCode`. Zero means both preview configurations opened and a long message expanded in Automatic mode. The test also checks synthetic blur, version comparison, sound generation, legacy and named preferences, three queued banners, private mode and muting. This does not exercise permissions, source app delivery or startup. There is no signed installer yet.
