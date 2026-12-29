# ThumbHop Desk

Control Windows with an Xbox controller. Open your game launchers, switch apps, change the volume, type and move the cursor without a mouse or keyboard.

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

1. Download the program from the [latest release](../../releases/latest), put it in its own folder and open it. It is not signed, so Windows may show a SmartScreen warning.
2. Turn on "Start with Windows" in the Settings tab to have it always ready.

To remove it, turn that off, quit from the icon next to the clock, then delete the file and `%APPDATA%\ThumbHop Desk`.

## Use

Hold **View** for the quick menu.

Games in exclusive full screen pause while the menu is open, and an online game may disconnect. Nothing pauses while a known anti-cheat is running, and you can turn this off in the settings.

[All shortcuts, mouse mode and known limits](docs/guide.md)

## Privacy

It reads the controller and the name of the program in front, and stores only your settings on your PC, including your controllers' names and Bluetooth addresses. It goes online only to check GitHub for updates, once a day, which you can turn off, and sends no data about you. [Privacy policy](docs/privacy.md)

## License

[MIT](LICENSE). Icons from [Lucide](https://lucide.dev), under the [ISC license](THIRD_PARTY_LICENSES).
