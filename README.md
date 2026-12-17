# AI Status

**English** · [Русский](README.ru.md)

A desktop widget for Windows and macOS that shows how much of your Claude limits you have used: in the current 5-hour
window and this week. The 5-hour percentage is always visible in the tray or the menu bar.

<img src="docs/images/en/windows-widget-brief.png" width="286" alt="Brief view"> <img src="docs/images/en/windows-widget-detailed.png" width="286" alt="Detailed view">

- Two rings with percentages and reset times; the colour changes at 70% and 90%.
- A brief view and a detailed one with the account, plan and balance.
- English and Russian interface, light and dark themes.
- Starts with the system, hidden if you like; can stay on top of all windows.
- Spends no tokens and does not read passwords or keys.

## Installation

You need the **Claude Code CLI** (the `claude` command), signed in to your account.

| System | File on the releases page |
|---|---|
| Windows 10 and 11 | `AIStatusSetup.exe` (installer) or `AIStatus.exe` (portable) |
| macOS 13 and later | `AIStatus.dmg` |

The files are not signed, so the system warns you on the first run. The [help](docs/HELP.md) explains how to allow it and
what all the settings do.

## Building

**Windows:** `build.cmd`. The compiler that ships with the system is enough. The result is in `dist`.

**macOS:** `bash macos/build.sh`, needs Xcode. Tests: `cd macos && swift test`.

| Folder | What is in it |
|---|---|
| `src/app`, `src/setup`, `src/shared` | the Windows program and installer (C#, WPF) |
| `macos` | the macOS program (Swift, AppKit and SwiftUI) |
| `tools` | drawing of the icon and the help pictures |
| `docs` | help and release notes |

GitHub builds both versions on every push to `main`. To make a release:

1. Change `Version` in `src/shared/Product.cs`; both systems share it.
2. Update `CHANGELOG.md` and add `docs/releases/vX.Y.Z.md`.
3. Push the tag `vX.Y.Z`. GitHub builds the files and creates a draft release for you to check and publish.

## License

© 2026 Voroshilov Dmitriy, avaryclan@gmail.com

Free for noncommercial use: [PolyForm Noncommercial License 1.0.0](LICENSE.txt).

An unofficial program, not affiliated with Anthropic. Claude is a trademark of Anthropic.
