# ThumbHop Desk

Control Windows with an Xbox controller, no mouse or keyboard needed: open your game launchers, switch or close apps, see notifications, change the volume, move the cursor and type.

The Windows sibling of [ThumbHop](https://github.com/thalissonbarbosas/thumbhop) for Android. In English, Brazilian Portuguese and Spanish, with dark and light themes.

<p align="center">
  <img src="docs/quick-menu.png" width="49%" alt="Quick menu with two apps, open apps, notifications, quick settings, keyboard, mouse mode and settings">
  <img src="docs/shortcuts.png" width="49%" alt="Shortcuts tab, with the button for each action">
</p>
<p align="center">
  <img src="docs/mouse-mode.png" width="49%" alt="Mouse tab, with the cursor speed and the button for each command">
  <img src="docs/settings.png" width="49%" alt="Settings tab in the Light theme, with the theme, the language, startup and updates">
</p>

## Install

Needs Windows 11 and an Xbox controller.

1. Download the program from the [latest release](../../releases/latest) and put it in a folder of your own. There is no installer.
2. Open it. The program is not signed, so Windows may show a SmartScreen warning.
3. To have it always ready, turn on "Start with Windows" in the Settings tab.

From version 1.1.0, new versions are installed from the Settings tab. The program looks for one every day and tells you, but only installs it when you choose to.

It stays next to the clock. To remove it, turn off "Start with Windows", quit from that icon, then delete the file and `%APPDATA%\ThumbHop Desk`.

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

## Limits

- While you play, the game still sees the buttons you press for a shortcut.
- The quick menu may not appear over some games in exclusive full screen. Borderless works.
- It cannot control programs that run as administrator, or the permission prompts of Windows.
- Only controllers that Windows sees as Xbox controllers work. Tested with an Xbox controller over Bluetooth.
- Controllers can only be renamed when connected by Bluetooth.

## Privacy

ThumbHop Desk reads the controller and the name of the program in front, to know when a game opens and which app it is about to close. It only uses the network to ask GitHub for the latest version of this program, every day or when you choose to, and to download it. No data about you or your PC goes along, and the daily check can be turned off in the settings. It stores only your settings, including the names you give your controllers with their Bluetooth addresses, in `%APPDATA%\ThumbHop Desk\config.ini`.

## Build

Needs nothing but Windows, which comes with the C# compiler it uses.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

It runs the tests, then puts the program in `out\ThumbHopDesk.exe`.

To release, bump the version in `src\Program.cs`, add its section to `CHANGELOG.md` and run `release.ps1`. It puts the files of the release in `out\release`.

## License

[MIT](LICENSE). Icons from [Lucide](https://lucide.dev), under the [ISC license](THIRD_PARTY_LICENSES).