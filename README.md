# DesktopPet · Pawtime

[![Windows build](https://github.com/yug4nk/DesktopPet/actions/workflows/windows.yml/badge.svg)](https://github.com/yug4nk/DesktopPet/actions/workflows/windows.yml)
[![Windows x64](https://img.shields.io/badge/Windows_x64-Releases-BA4922)](https://github.com/yug4nk/DesktopPet/releases)

Pawtime puts a small dog or cat above your Windows desktop. It wanders, takes naps and can remind you when you spend too long on a site or in an app you choose.

![Pawtime pet chooser showing a golden retriever, Labrador, Pomeranian, Persian cat, orange tabby and tuxedo cat](docs/gallery.png)

## Meet your pet

1. On 64-bit Windows 10 or 11 with .NET Framework 4.8, [build Pawtime locally](#build-and-test) or check [Releases](https://github.com/yug4nk/DesktopPet/releases) for a portable Windows build. Extract the ZIP before launching. The executable is unsigned.
2. Run it, pick one of six pets, give it a name, set the size and click **Bring home**.
3. Click the pet to nap or wake it. Drag to reposition it. Right-click for settings, a wave, a break or **Quit Pawtime**.

Click the tray icon or launch Pawtime again to reopen the chooser. One pet appears at a time on the primary screen.

## Run

**Requirements**

- Windows 10 or 11 (64-bit)
- NET Framework 4.8

**How to run Pawtime**

- Download or clone this repository.
- Open the repository folder in File Explorer.
- Open PowerShell in the repository folder and run:
.\build.cmd
- Alternatively, double-click the build.cmd file to start the build.
- Once the build completes successfully, a dist folder will contain the compiled application.
- Open the dist folder and double-click Pawtime.exe to launch the application.
- Choose your favourite pet, give it a name, adjust its size and click Bring home.
- You do not need to build the application again every time you want to use it. Simply launch Pawtime.exe from the dist folder.

## Set up focus reminders

Focus is off on first launch. Right-click your pet, choose **Focus settings**, and try **Practice run** to learn the countdown without closing anything.

- Enter domains such as `instagram.com`, paths such as `youtube.com/shorts`, or Windows process names such as `Discord.exe`. Separate entries with commas. A domain rule includes subdomains.
- Choose 5–300 seconds and optionally set working hours. Enable focus and save to get reminders. The countdown and paw animation take about five additional seconds.
- Grab the pet before its paw lands to get 70 more seconds. The menu also supports a 15-minute snooze and exceptions for the last match.

**Automatic actions require a separate opt-in.** Checking **Close tabs and minimize apps** lets Pawtime close matching tabs and minimize matching app windows. Closing a tab can lose unsaved work. Keep two or more tabs in the same window for automatic closing.

<details>
<summary>See the focus settings</summary>

![Pawtime focus rules, schedule and practice controls](docs/focus.png)

</details>

### Browser compatibility

| Browser | How Pawtime closes a tab |
| --- | --- |
| Chrome, Brave, Edge, Firefox | Invokes the selected tab’s close button through Windows UI Automation |
| Opera, Opera GX | Rechecks the foreground window, selected tab and address, then sends Ctrl+W |

These six browsers were tested with disposable tabs. The Opera tests exercised the close action directly. Other Chromium and Firefox derivatives may work if they expose compatible controls. Browser updates, full-screen mode and custom tab layouts can affect detection. Opera’s keyboard shortcut depends on which window has focus at that instant.

If a tab stays open, check the site rule, both focus checkboxes, scheduled hours and exceptions. Wake the pet, click inside the page to leave the address bar, then keep the tab in front until the animation finishes. A rule for `youtube.com/shorts` only matches Shorts. Use `youtube.com` for the whole site.

## Privacy and removal

The app works offline. While focus is active, it checks the foreground process and supported browsers’ address and tab controls, including private windows. It has no telemetry, account, cloud API or browser extension. Preferences, exceptions and daily counts are stored in `%LOCALAPPDATA%\Pawtime\settings.xml`. Exceptions can contain site paths.

To uninstall, quit from the pet menu and delete the executable. Remove the settings folder too if you want to reset your preferences.

## Build and test

From a Windows PowerShell prompt at the repository root, run the command you need.

| Command | Result |
| --- | --- |
| `.\build.cmd` | Compiles the app to `dist\Pawtime.exe` |
| `.\build.cmd test` | Builds and runs 19 offline checks |
| `.\build.cmd test --ui` | Runs six additional checks on an interactive Windows desktop |

The script uses the x64 .NET Framework C# compiler and WPF assemblies supplied with Windows. All 48 pet poses are embedded in the executable. No NuGet restore is required. Tests use a separate folder under `dist` and leave your browser tabs alone.

See [the contributor guide](CONTRIBUTING.md) for the source layout, artwork conventions and manual browser tests.

