# HaloNotify for Windows

Customize how Windows notification banners look, where they appear and how long they stay on screen.

| Platform | Availability |
| --- | --- |
| **Windows 11 x64** | Supported. The current installer requires Developer Mode. |
| **Linux** | Planned. No build or release date yet. |

Beta v0.9.1-beta.2 | C# and WPF | MIT license | [Version history](CHANGELOG.md)

![Expand animation with a demo message](docs/screenshots/expand.gif)

## Everyday controls

- **Position and monitor** place banners at the top center or top right of your primary display, a selected display or the display under the pointer.
- **Style** combines Dark, Light or Auto (Windows app theme) with Compact, Wide or Automatic width. Automatic expands up to 620 device-independent pixels and wraps long messages. Choose a duration and Expand, Fade or None.
- **Banner actions** let you hover to pause, then right-click or select the close hint to dismiss. Left-clicking asks Windows to open the source app. Some apps cannot be opened this way, and the click does not navigate to a particular message.
- **Tray menu** lets you connect, disconnect, change styles and preview a banner. Right-click the ring to open it.
- **Connection** shows the current listener state. A green tray dot appears after the first successful read. If Windows stops responding, HaloNotify retries after 1, 2, 4, 8 and 16 seconds, then every 30 seconds. Disconnect cancels retries. If Windows reports that access is off, review your privacy settings and select **Connect**. Right-click the tray icon and use **Muted apps** to mute the most recent sender or unmute a stored app.
- **Private mode** hides message text on HaloNotify banners. It does not change Windows notifications or screen-sharing settings.
- **Start at sign-in**, **Open in tray** and **Auto-connect** are independent. Enable all three after granting access for a quiet sign-in. Double-click the tray icon or launch again to reopen settings.
- **Pause for full-screen apps and presentations** uses the Windows shell's busy, full-screen and presentation states. During a pause HaloNotify skips banners instead of replaying them later. Detection depends on the foreground app.
- **Preview** appears beside the controls on wide windows and above them on narrow windows. Hover anywhere on the illustration to replay the current style, including the countdown and exit. Click the card or choose **Preview notification** to show a silent desktop banner. Use **Play sound** to hear the selected tone separately. Use **Replay** to repeat the animation without moving the pointer.

## Screenshots

![Two-column settings and preview on wide displays](docs/screenshots/wide.png)

| Settings | Notification previews |
| :---: | :---: |
| <img src="docs/screenshots/settings.png" width="330" alt="HaloNotify settings with the top center position and Expand animation selected"> | **Dark / Compact**<br><br><img src="docs/screenshots/midnight.png" width="356" alt="Dark compact notification with a blue gradient ring"><br><br>**Light / Wide**<br><br><img src="docs/screenshots/pearl.png" width="460" alt="Light wide notification with a blue gradient ring"> |

### Frosted glass

| Dark | Light |
| :---: | :---: |
| ![Dark glass with the blurred illustration behind the notification](docs/screenshots/glass-dark.png) | ![Light glass with dark text over the same illustration](docs/screenshots/glass-light.png) |

These examples use the built-in message. The settings preview uses an illustration, so you can explore the effect without sharing notifications or desktop pixels. On the desktop, a plain background will produce a more uniform tint.

## Tray shortcuts and sound

<img src="docs/screenshots/tray.png" width="208" alt="Dark HaloNotify tray menu with quick settings">

Choose Soft ping, Bubble, Crystal, Low tap, Breeze or Muted under **Sound** in the tray or settings. Live notifications play the selected tone unless you choose Muted. Changing the selection, replaying the animation and previewing from the tray are silent. Windows sounds are separate and may also play. Mute HaloNotify if you prefer the original app sounds.

## Install or preview on Windows 11 x64

This is an unsigned test build. Installing it replaces the previous HaloNotify installation. Returning to an older version requires uninstalling the beta first. [Read the beta test guide](docs/BETA.md) for verification, known limitations and feedback instructions.

Open **HaloNotify-Setup-0.9.1-beta.2.exe** to compare frosted Light and Dark with a built-in illustration. No settings change until you choose **Install HaloNotify 0.9.1-beta.2**. The installer contains the compiled app and requires Windows 11 Developer Mode for package registration. It restarts HaloNotify, preserves the existing package identity and checks the installed version. Check the version next to the app name after launch.

## Check your first notification

1. Open **HaloNotify** from Start. Choose **Connect** and review the Windows notification access prompt. Only grant access if you want HaloNotify to read your notifications.
2. Wait for **Connected**. Move Settings to the display where you want the test to appear. Choose **Test delivery**.
3. Look for a silent notification and a **Test passed** message. The test goes through Windows Notification Center and opens on the Settings display. Your normal monitor and sound choices stay the same.

**Preview notification** works offline. **Test delivery** checks the live Windows connection. The test expires after 15 seconds. If it times out, check Windows notification permissions for HaloNotify and make sure banners are not paused or muted in HaloNotify. Other apps can have their own notification settings.

## Run a preview from source on Windows

Install the .NET 10 SDK and Windows 11 SDK (tested with 10.0.26100.0). The build uses the Windows .NET Framework 4.8 runtime assemblies and Roslyn directly. No NuGet downloads.

From PowerShell in this directory:

```powershell
.\build.ps1
.\bin\HaloNotify.exe
```

Select **Preview notification**. Closing Settings hides the app in the system tray. Choose **Exit** before rebuilding or registering.

## Connect live notifications (developer setup)

1. Use a Windows 11 development machine with Developer Mode enabled for loose package registration. The .NET 10 SDK and Windows 11 SDK are required for source builds.
2. Double-click **Install.cmd** in the project folder. It calls Windows PowerShell 5.1 for setup. This builds, registers and launches the app for the current user. It does not change Developer Mode or execution policy.
3. Follow **Check your first notification** above. For an optional external test, run `.\install.ps1 -TestNotification`. This submits a silent Windows toast with a timestamp and suppresses its native popup. Check Win+N for the timestamp and look for the matching HaloNotify banner at the top. A submission message alone does not confirm delivery. If access was denied, check Windows notification access privacy settings.
4. Open **HaloNotify** from Start whenever you want. Setup copies the app to `%LOCALAPPDATA%\HaloNotify\App\0.9.1.0`. Keep that folder in place. **Start at sign-in** controls launch. **Auto-connect** separately remembers your choice to listen if permission is still granted. Disconnect turns off reconnect. To remove the registration, exit and run `Get-AppxPackage -Name TfMarra5.HaloNotify | Remove-AppxPackage`.

## Troubleshooting startup

**Retry startup check** means Windows did not return the sign-in setting. HaloNotify keeps the last confirmed value and retries while Settings is visible. Clicking the label checks again without changing the setting. If you see **Startup in Windows**, review HaloNotify under **Settings > Apps > Startup**. A managed setting follows Windows policy.

## Updates

Beta builds are opt-in. Current installations check for newer stable versions only. Use the matching versioned installer to try a beta. The Windows package version for this build is `0.9.1.0`.

**Coming from 0.5 or earlier?** Use the versioned setup executable once. Running Install.cmd from an old checkout rebuilds that old version. The older checker can only open a web page.

The installed app checks [GitHub Releases](https://github.com/TfMarra5/HaloNotify/releases) on launch. Disable **Update automatically on launch** in System to opt out. **Check for updates** lets you review the version before installing manually. Builds launched from the source folder skip automatic updates.

A newer stable release downloads in the background. HaloNotify checks the executable size, GitHub SHA-256 digest, assembly name and version before requesting registration. Windows switches versions on activation. HaloNotify attempts to reopen itself when idle. If a banner or permission prompt is active, exit from the tray and reopen from Start when convenient. An offline check leaves the current version running.

This experimental channel trusts the GitHub project and its release maintainers. The digest checks file integrity. The executable has no independent publisher signature. Only stable releases with a matching executable are eligible. Source commits alone never trigger installation.

## Privacy and limitations

Notification access exposes potentially private messages. The app reads Notification Center locally every second, ignores the initial history and queues newly observed notifications in time order. Notifications that disappear between checks can be missed. The queue stays in memory and clears on disconnect. The app saves named style and consent preferences, plus muted app names and IDs. Older numbered settings are read on upgrade. No telemetry. Update checks send the app version to GitHub in the user agent and request public release metadata. Eligible updates also download the executable. Notification content stays local. Disconnect before screen sharing, as the overlay can show messages even during Do Not Disturb.

Windows banners remain active. Use **Manage duplicate banners in Windows** to open notification settings. To avoid duplicates, disable banners for individual apps in Windows Settings while keeping Notification Center delivery enabled. Restore those settings if you stop using HaloNotify. Native action buttons remain in Notification Center. Choose **Surface > Frosted glass** to opt into a still blur. With consent, the app reads the rectangle behind each new banner once, blurs the pixels in memory and clips the result to the rounded card. The background stays frozen while the banner is open. No screen data is saved or transmitted. Selecting **Translucent** turns off this feature. High contrast mode also skips it.

## Smoke test

With HaloNotify closed, run `(Start-Process .\bin\HaloNotify.exe -ArgumentList --test -Wait -PassThru).ExitCode`. Zero means both preview configurations opened and a long message expanded in Automatic mode. The test also checks hover replay, logo cropping, release metadata, download integrity, synthetic blur, version comparison, sound generation, legacy and named preferences, three queued banners, private mode and muting. Simulated failures cover reconnection, cancellation and startup labels. Real notification permissions, source app delivery and startup still need an installed Windows build. There is no signed installer yet.


## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for a source map, local checks and release instructions.
