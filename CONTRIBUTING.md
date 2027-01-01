# Contributing to HaloNotify

Use Windows 11 x64, the .NET 10 SDK and the Windows 11 SDK. Start with a preview build. No notification permission or registration is needed for the offline tests.

```powershell
.\build.ps1
$app = Start-Process .\bin\HaloNotify.exe -ArgumentList --test -Wait -PassThru
if ($app.ExitCode) { throw "Smoke test failed ($($app.ExitCode))" }
```

## Where to start

Most files implement part of the same WPF window, `Halo`. The app uses shared controls as state. Read the indicated files in `src/` for the change you want to make.

| Task | Files | What to check |
| --- | --- | --- |
| Change notification layout or animation | BannerView.cs | The desktop and preview share this view. Try narrow and long messages. |
| Change preview behavior | Preview.cs | Hover repeatedly, switch themes, try None and enable private mode. |
| Change glass | Glass.cs, Banners.cs | Verify a colored background and a plain one. Keep desktop sampling limited to the opt-in card area. |
| Change delivery | WindowsNotifications.cs, Listener.cs, Banners.cs | Check ordering, pause, muted apps and disconnect with messages queued. |
| Test Windows delivery | DeliveryCheck.cs, Listener.cs, Banners.cs | Verify a matching test from the installed app, an unrelated sender, timeout and disconnect. Keep tests silent and avoid changing the preferred monitor. |
| Change reconnection | RetrySchedule.cs, Listener.cs, WindowsAsync.cs | Test timeouts, permission loss and late results after disconnect. |
| Change sign-in behavior | WindowsStartup.cs, AppxManifest.xml | Preserve the task ID. Check disabled, managed and unavailable states. |
| Add a setting | Settings.cs, Preferences.cs, Halo.cs | Keep option order stable for legacy files. Check the tray menu and restore after restart. |
| Style the app | Controls.cs, Shell.cs, Audio.cs | Check keyboard navigation, narrow layouts and muted sound. |
| Change updates | Release.cs, Updates.cs | Test malformed metadata, older versions and a modified download. |

The versioned installer in `dist/` is built from `setup/Setup.cs`. Its sample uses the same preview controls, with no notification or screen permission. Pass `--verify` to validate and extract the embedded package under `dist/verify` without registering it.

## Future Linux support

The current app targets Windows 11 x64. Keep reusable policies such as the delay sequence in `RetrySchedule.cs` independent of Windows types. The WPF interface and Windows integrations for notifications, tray controls, startup and installation are platform-specific.

A future Linux port should first test delivery on a named desktop environment, including coexistence with its notification service. Decide how to display banners and handle permissions there before promising support for a distribution. There is no Linux build yet.

## Screenshots and checks

Run `Start-Process .\bin\HaloNotify.exe -ArgumentList --screenshots -Wait` from the repository root to regenerate the settings and banner PNGs. The fixtures in `tests/Screenshots.cs` use a local illustration and a fixed clock. Review the images before committing.

The exit codes in `tests/SmokeTest.cs` identify failing checks. Add offline fixtures to `tests/Checks.cs`. Listener and startup checks live in `tests/ReliabilityChecks.cs`. To test live delivery, follow the developer setup in the README. Keep personal messages out of screenshots and issue reports.

Format changes with `dotnet format whitespace src --folder` and `dotnet format whitespace tests --folder`.

## Maintaining the update channel

Use a new, increasing numeric `X.Y.Z.0` in `AppxManifest.xml` for every distributed build, including betas. Windows compares the numeric version. Changing only the suffix would reopen the same installed version. Set `release-channel.txt` to `beta.N` or `stable`. For example, this beta uses `0.9.1.0` and `beta.2`. Its successor must be at least `0.9.2.0`.

```powershell
.\build.ps1
.\verify-release.ps1 -Tag v0.9.1-beta.2
```

The optional tag argument checks the name locally without creating a tag. The script compares the five embedded files, runs the extracted app's tests and stages the verified files in `dist/packages/<version>/`. The branch build does not publish. Pushing a matching version tag triggers publication. Beta tags create a pre-release with the installer and checksums. Stable tags also include the standalone app executable for updates. Protect release tags and restrict publishing access.

The installed app keeps its existing manifest, capabilities and logos. Changes to package metadata, new dependencies or branding assets require a fresh installation. Test live registration, restart and preference retention on a Windows development machine before publishing. Until a signed installer is available, document the trust model in release notes.
