# Testing HaloNotify 0.9.1-beta.2 on Windows 11 x64

This build is for testers with Developer Mode already available. Preview works without registration or notification access. Setup is unsigned. It does not change Windows security settings. Linux support is planned.

## Before you install

Use the versioned installer and the matching SHA256SUMS.txt from the same trusted build. In PowerShell, run the following command next to the files.

```powershell
Get-FileHash .\HaloNotify-Setup-0.9.1-beta.2.exe -Algorithm SHA256
```

Compare the hash with the line for that installer. Stop if they differ. Matching hashes check file integrity and do not authenticate the publisher.

Installing replaces the previous version and restarts HaloNotify. Make a note of your preferences before testing. To roll back, exit from the tray, uninstall HaloNotify in **Settings > Apps > Installed apps** and run a trusted older installer. You may need to restore your preferences or grant notification access again.

## What to try

| Test | Expected result |
| --- | --- |
| Open setup and try Light and Dark | The preview works before installation. |
| Install over 0.9.0-beta.1 | Settings show 0.9.1-beta.2 and keep the previous style. |
| Connect and choose Test delivery | A silent test banner appears on the Settings display. A confirmation follows. |
| Hover over the preview with different durations | The animation replays with the chosen countdown. |
| Click the card, Preview notification and the tray preview | The desktop banner opens silently. Check that the Windows volume stays unchanged. |
| Select a tone and choose Play sound | Selecting a tone is silent. The button plays it once and is disabled for Muted. |
| Choose Private mode | The banner hides message text. Native Windows notifications are separate. |
| Close Settings, then open HaloNotify from Start | The running app reopens with a single tray icon. |
| Check for updates | Only newer stable releases qualify. |

Native Windows banners can appear as well. If the test times out, check notification access, muted apps and full-screen pause. The glass effect samples the background once when the banner opens.

## Report a problem

Use [GitHub Issues](https://github.com/TfMarra5/HaloNotify/issues) with your app version, Windows build, display scaling, whether you upgraded or installed fresh, steps to reproduce, expected result and actual result. Include the displayed error code if available. Use a demo notification and crop any screenshots to exclude personal content. Never post notification history or preference files.
