# HaloNotify version history

This file tracks development builds for Windows 11 x64. Published downloads are listed separately in [GitHub Releases](https://github.com/TfMarra5/HaloNotify/releases).

## 0.9.1-beta.2

- Show silent previews from Settings, the preview card and the tray. Changing the sound selection is silent too.
- Add **Play sound** to listen on demand. Live notifications still use the chosen tone.
- Test preview and live audio separately without playing sound during automated tests.

## 0.9.0-beta.1

- Identify test builds in Settings and setup. Show the Windows requirement and unsigned status before installation.
- Remove the dark square behind HaloNotify's own icon in light banners.
- Verify every embedded file, run the packaged app's offline tests and generate SHA-256 checksums.
- Keep beta installers separate from the automatic stable update channel.

## 0.8.0

- Use **Test delivery** while connected to check whether a silent Windows notification reaches the banner on the Settings display.
- Show a timeout or Windows error when the test cannot confirm delivery. Ignore stale test results and messages from other senders.
- Keep the regular sound, preferred monitor and most recent sender unchanged during the check.

## 0.7.0

- Retry temporary notification failures with increasing delays. Stop when Windows reports missing permission or the user disconnects.
- Keep the last confirmed sign-in preference during a failed lookup and allow a read-only retry.
- Identify Windows 11 x64 in Settings and setup. Document future Linux support.

## 0.6.1

- Provide a standalone setup with a local preview.
- Improve frosted Light contrast, icon padding and hover replay on smaller displays.

## 0.6.0

- Share banner rendering between Settings and desktop previews.
- Add automatic checks for stable releases and validate the update payload.
- Organize source files, tests and contributor documentation.

## 0.5.0

- Queue live notifications and add privacy, startup and monitor controls.
