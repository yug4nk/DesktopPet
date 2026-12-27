# Contributing to DesktopPet

Run `.\build.cmd test` on x64 Windows before submitting a change. For UI changes, also run `.\build.cmd test --ui` on an interactive desktop. The test program stores temporary data under `dist\testdata`.

## Source layout

| File | Responsibility |
| --- | --- |
| `src/Main.cs` | Startup and reopening settings in the existing instance |
| `src/Panel.xaml` and `src/Panel.cs` | Pet chooser, preview, focus settings and local preferences |
| `src/Pet.cs` | Transparent overlay, walking, interaction, timers and tray menu |
| `src/Focus.cs` | Rule matching, Windows accessibility controls and action checks |
| `tests/Checks.cs` | Offline regression tests and optional UI checks |

The six sets of original AI-generated pet cutouts live under `src/art`. The first digit in `p00.png` identifies the pet. The second digit selects sitting, head tilt, sleep, waving, or one of four walking poses. Keep transparent backgrounds and make sure each new image is yours to publish.

## Manual browser checks

Use a disposable profile with two test tabs and no unsaved work. Start in reminder mode with a five-second rule for a test page. Confirm that a reminder leaves both tabs open. Enable automatic actions only for the test and check each of the following.

- Grabbing the pet during the countdown cancels the action.
- Switching windows or tabs during the animation cancels the pending close.
- Staying on the matching tab closes that tab and preserves its neighbor.
- Pawtime leaves the last tab open.

Test Opera and Opera GX separately because they use a keyboard shortcut. Check the active window before testing. Turn off automatic actions and remove the test rule when finished.

For bug reports, include your Windows version, browser version, tab layout and steps to reproduce. Redact private URLs, personal information and account names. Keep settings files, build output and browser profiles out of commits.
