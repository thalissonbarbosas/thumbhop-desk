# ThumbHop Desk guide

## Shortcuts

Hold **View** alone for the quick menu, or hold it and press another button.

| View + | Action |
|---|---|
| RB | App 1 |
| LB | App 2 |
| A | Open apps |
| Y | Notifications |
| B | Quick settings |
| X | Touch keyboard |
| Menu, for 1 second | Mouse mode |
| L3 | ThumbHop Desk settings |

You can change every button and both apps in the settings. The apps start as the game launchers it finds: Playnite, Xbox or Steam.

With an NVIDIA card, R3 and the D-pad control the NVIDIA overlay: up for the statistics, right for the level of detail, down for the panel.

## Mouse mode

It turns on by itself in notifications, quick settings and the keyboard, and off again when you return to where you were or a game opens in full screen. Where the controller already works (the Xbox app, the open apps screen, Game Bar, Playnite in full screen and Steam Big Picture) it waits, so the two do not answer to the same button. In the desktop version of Playnite, which has no controller support, any button or stick turns it on. While it is off or waiting, the cursor is hidden until a real mouse moves.

Games in exclusive full screen are paused while the quick menu is open, because they would react to the same buttons. An online game may disconnect if it stays paused, so this can be turned off in the settings. Nothing is paused while a known anti-cheat is running.

| Control | Action |
|---|---|
| Left stick | Move the cursor, LT for slower, RT for faster |
| Right stick | Scroll |
| A | Click, hold to drag |
| X | Right click |
| B | Back, hold for 2 seconds to close the app in front |
| Y | Touch keyboard |
| D-pad | Arrow keys, with LT up and down change the volume |
| LB / RB | Previous or next tab |
| L3 | Switch to the last app |
| R3 | Open apps |
| Menu / View | Enter / Esc |

## Updates

The program looks for a new version every day and tells you, but only installs it when you choose to, in the Settings tab. The Microsoft Store version has none of this: the Store updates it. Versions before 1.1.0 have no updater: download a newer one by hand once.

## Limits

- While you play, the game still sees the buttons you press for a shortcut.
- The quick menu may not appear over some games in exclusive full screen. Borderless works.
- It cannot control programs that run as administrator, or the permission prompts of Windows.
- Only controllers that Windows sees as Xbox controllers work. Tested with an Xbox controller over Bluetooth.
- Controllers can only be renamed when connected by Bluetooth.

## Build

Needs nothing but Windows, which comes with the C# compiler it uses.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

It runs the tests, then puts the program in `out\ThumbHopDesk.exe`.

To release, bump the version in `src\Program.cs`, add its section to `CHANGELOG.md`, merge it and run the **Release files** workflow in the Actions tab. It keeps the program, its hash and the notes to publish. For the Microsoft Store, see [microsoft-store.md](microsoft-store.md).
