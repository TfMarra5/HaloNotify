# HaloNotify

Animated notification overlays for Windows 11 x64. Built with C# and WPF. MIT licensed, experimental v0.3.

Choose a centered capsule or a top-right card on the primary display. Combine Midnight or Pearl with Compact, Wide or Automatic width, three durations and expand, fade or no motion. Click a banner to dismiss it. Right-click the tray ring to connect, disconnect, change any style option or preview a banner. Automatic width measures the text, expands up to 620 device-independent pixels and wraps long messages.

## Screenshots

| Settings | Notification previews |
| :---: | :---: |
| <img src="docs/screenshots/settings.png" width="330" alt="HaloNotify settings with the top center position and Expand animation selected"> | **Midnight · Compact**<br><br><img src="docs/screenshots/midnight.png" width="356" alt="Dark compact notification with a turquoise ring"><br><br>**Pearl · Wide**<br><br><img src="docs/screenshots/pearl.png" width="460" alt="Light wide notification with a turquoise ring"> |

Both banners use the built-in preview message. Try them without granting notification access.

## Tray shortcuts and sound

<img src="docs/screenshots/tray.png" width="208" alt="Dark HaloNotify tray menu with quick settings">

Choose **Sound > Soft ping** or **Muted** in the tray or settings. Each banner and manual preview plays a short locally generated tone by default. Windows sounds are separate and may also play. Mute HaloNotify if you prefer the original app sounds.

## Run a preview

Install the .NET 10 SDK and Windows 11 SDK (tested with 10.0.26100.0). The build uses the Windows .NET Framework 4.8 runtime assemblies and Roslyn directly. No NuGet downloads.

From PowerShell in this directory:

```powershell
.\build.ps1
.\bin\HaloNotify.exe
```

Select **Preview notification**. Closing Settings hides the app in the system tray. Choose **Exit** before rebuilding or registering.

## Connect live notifications (developer setup)

1. Use a Windows 11 development machine with Developer Mode enabled for loose package registration. Keep the build folder in place.
2. Run `.\install.ps1` from the repository root in Windows PowerShell 5.1. This builds, registers and launches the app for the current user. It does not change Developer Mode or execution policy.
3. Select **Connect notifications** and review the Windows consent prompt. Wait a few seconds and run `.\install.ps1 -TestNotification`. This submits a silent Windows toast with a timestamp and suppresses its native popup. Check Win+N for the timestamp and look for the matching HaloNotify banner at the top. A submission message alone does not confirm delivery. If access was denied, check Windows notification access privacy settings.
4. Optional startup at sign-in opens settings. Connecting is manual each session. To remove the registration, exit and run `Get-AppxPackage -Name TfMarra5.HaloNotify | Remove-AppxPackage`.

## Updates

Choose **Check for updates** in Settings or the tray menu. This compares the local package version with the manifest on the main branch. Commits without a version bump do not trigger alerts. A newer version offers to open this page. No code is downloaded or run by the checker.

To update, exit from the tray, get the latest source with `git pull --ff-only` in a clean clone or extract a fresh [source ZIP](https://github.com/TfMarra5/HaloNotify/archive/refs/heads/main.zip), then run `.\install.ps1` from the updated source folder in Windows PowerShell. Keep the registered folder in place.

## Privacy and limitations

Notification access exposes potentially private messages. The app reads Notification Center locally every second, ignores the initial history and displays the newest new generic toast with its app logo when available. It saves only style preferences. No telemetry. Manual update checks request the public manifest from GitHub with the app version in the user agent. Notification content stays local. Disconnect before screen sharing, as the overlay can show messages even during Do Not Disturb.

Windows banners remain active. Use **Manage duplicate banners in Windows** to open notification settings. To avoid duplicates, disable banners for individual apps in Windows Settings while keeping Notification Center delivery enabled. Restore those settings if you stop using HaloNotify. Native action buttons remain in Notification Center. Brief or simultaneous alerts can be missed. Choose **Surface > Frosted glass** to request background blur. This effect combines a tinted gradient with an experimental acrylic request through the undocumented Windows composition API. A successful request does not guarantee visible blur. Windows can disable blur depending on accessibility, transparency and power settings. The default Translucent option works without it.

## Smoke test

With HaloNotify closed, run `(Start-Process .\bin\HaloNotify.exe -ArgumentList --test -Wait -PassThru).ExitCode`. Zero means both preview configurations opened and a long message expanded in Automatic mode. Exit code 3 indicates Acrylic was unavailable, and 4 indicates sizing failed. This does not exercise permissions, source app delivery or startup. There is no signed installer yet.
