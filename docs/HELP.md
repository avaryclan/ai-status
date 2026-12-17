# AI Status help

**English** · [Русский](HELP.ru.md)

- [What you need](#what-you-need)
- [Installation](#installation)
- [The widget](#the-widget)
- [The tray and menu bar icon](#the-tray-and-menu-bar-icon)
- [The menu](#the-menu)
- [Settings](#settings)
- [Troubleshooting](#troubleshooting)
- [Where the data comes from](#where-the-data-comes-from)
- [Uninstalling](#uninstalling)

## What you need

- Windows 10 or 11 (64-bit), or macOS 13 or later (Apple silicon or Intel).
- The **Claude Code CLI**, that is, the `claude` command in the terminal. The Claude app alone is not enough.
- To be signed in: run `claude` in the terminal and sign in to an account with a subscription.

To check, run `claude auth status`. The answer should contain `"loggedIn": true`.

## Installation

### Windows

1. Download `AIStatusSetup.exe` from the release page and run it. Administrator rights are not needed.
2. If SmartScreen appears, click **More info** → **Run anyway**: the file is not signed.
3. Choose the language, the theme and the options, then click **Install**.

<img src="images/en/windows-setup.png" width="440" alt="Installer window">

The program goes to `%LOCALAPPDATA%\Programs\AIStatus`. A new version installs over the old one and keeps your settings.

You can also do without the installer: `AIStatus.exe` runs from any folder and keeps its settings next to itself.

### macOS

1. Download `AIStatus.dmg`, open it and drag AI Status to Applications.
2. Run AI Status. The app is not signed with an Apple certificate, so macOS blocks it.
3. Open **System Settings** → **Privacy & Security**, scroll down and click **Open Anyway**. You only do this once.

## The widget

| Brief | Detailed |
|---|---|
| <img src="images/en/windows-widget-brief.png" width="286" alt="Brief view"> | <img src="images/en/windows-widget-detailed.png" width="286" alt="Detailed view"> |

The pictures show the dark theme on Windows. By default the widget follows the theme of the system; you can also choose light or dark in the settings. On the Mac it looks
the same:

<img src="images/en/macos-widget.png" width="284" alt="The widget on macOS in the light theme">

- **5 hours.** How much of the current 5-hour window is used. Claude has no daily limit, only this rolling window.
- **Week.** How much of the weekly limit for all models is used.
- The reset time is under each ring. If there is none, the window has not started yet.
- **Colour:** green up to 69%, yellow from 70%, red from 90%. Grey means the data is out of date.

The detailed view adds:

- **Account**: the address you are signed in with.
- **Plan**: your Claude plan.
- **Balance**: what is left of the monthly limit for extra usage beyond the plan. "Extra usage is off" means it is not
  turned on. Claude Code does not report the balance of prepaid credits, so it is not shown.

Drag the widget by any point; it remembers its place. Normally it lies on the desktop, under other windows.

## The tray and menu bar icon

**Windows.** The icon shows the percentage of the 5-hour window, in the same colours as the rings. If you do not see it,
click the **^** arrow near the clock and drag the icon to the taskbar.

<img src="images/windows-tray.png" width="276" alt="Variants of the tray icon">

**macOS.** The menu bar shows a small ring and the percentage.

<img src="images/macos-menubar.png" width="384" alt="Ring and percentage in the macOS menu bar">

A left click shows or hides the widget, a right click opens the menu. Hover over the icon to see both limits.

## The menu

Opens with a right click on the icon or on the widget.

<img src="images/en/windows-menu.png" alt="Menu">

| Item | What it does |
|---|---|
| Refresh now | Gets the data without waiting for the next update |
| Show the widget | Shows or hides the widget |
| View | Switches between Brief and Detailed |
| Settings… | Opens the settings |
| About | Version, author, license |
| Quit | Closes the program |

## Settings

They take effect at once, there is nothing to save.

| Windows | macOS |
|---|---|
| <img src="images/en/windows-settings.png" width="370" alt="Settings on Windows"> | <img src="images/en/macos-settings.png" width="400" alt="Settings on macOS"> |

| Setting | Default | What it does |
|---|---|---|
| Language / Язык | English | Interface language: English or Russian |
| Theme | As in Windows / As in macOS | Light, dark, or the same as the system. On the Mac the menu always follows the system |
| Start with Windows (**Start at login** on the Mac) | chosen during installation on Windows, off on the Mac | Starts the program automatically |
| At startup open | The widget and the icon | The other choice is only the icon, with the widget hidden |
| Keep the widget on top of all windows | off | Otherwise the widget lies on the desktop, under other windows |
| Widget view | Brief | Detailed adds the account, plan and balance |

## Troubleshooting

When the data cannot be read, the rings turn grey, and the reason and the time of the last data appear below.

<img src="images/en/windows-widget-stale.png" width="286" alt="Widget with outdated data">

| Message | What to do |
|---|---|
| Claude Code CLI (the claude command) not found | Install the Claude Code CLI |
| Sign in first: run claude | Run `claude` in the terminal and sign in |
| The limits are not available | Check the internet connection. Only subscriptions have limits, API keys do not |
| Claude Code does not respond | Nothing: the program tries again in 3 minutes |
| Could not start Claude Code | Check that `claude` runs in the terminal |

## Where the data comes from

Every 3 minutes, and right after the 5-hour window resets, the program runs two commands of the installed Claude Code:

```
claude -p /usage
claude auth status
```

Neither calls a model or spends tokens. The program itself does not connect to anything, does not read passwords or keys
and does not send anything.

## Uninstalling

- **Windows:** Settings → Apps → AI Status → Uninstall.
- **macOS:** turn off **Start at login** in the settings, quit the program from its menu and move it from Applications to the Trash.
