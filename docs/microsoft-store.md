# Microsoft Store

The Store gets an MSIX package. Microsoft signs it for free after certification, so no certificate is needed. Rules checked on Microsoft Learn on December 29, 2026, Store Policies 7.20.

## What only the owner can do

1. **Open the account.** Start at [storedeveloper.microsoft.com](https://storedeveloper.microsoft.com), the only entry with no registration fee. Choose **Individual developer** and verify your identity with a government ID and a selfie. An individual account cannot become a company account later. ([source](https://learn.microsoft.com/windows/apps/publish/partner-center/open-a-developer-account))
2. **Reserve the name.** In [Apps and games](https://aka.ms/submitwindowsapp), choose **New product**, **MSIX or PWA app**, type `ThumbHop Desk` and choose **Reserve product name**. An unused reservation is lost after three months. ([source](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/reserve-your-apps-name))
3. **Copy the identity.** Open **Product management**, **Product identity** and copy `Package/Identity/Name`, `Package/Identity/Publisher` and `Package/Properties/PublisherDisplayName`. They are public in every installed package. ([source](https://learn.microsoft.com/windows/apps/publish/view-app-identity-details))
4. **Build the package.** Run the workflow below with those values.
5. **Submit it.** Fill in the pages below and choose **Submit for certification**, which takes up to three business days. ([source](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/app-certification-process))

## Build the package

```sh
gh workflow run msix.yml --ref main \
  -f name='<Package/Identity/Name>' \
  -f publisher='<Package/Identity/Publisher>' \
  -f publisher_display_name='<PublisherDisplayName>' \
  -f display_name='ThumbHop Desk'
```

`display_name` must be the reserved name. Download the `store-package` artifact and upload the `.msix` in it. It is unsigned on purpose: the Store signs it. Without values, the workflow builds a test package that the Store refuses.

The workflow also signs a copy with a certificate made for that run, installs it, opens it, checks the startup task and runs the Windows App Certification Kit. The `proof` artifact has the reports.

The kit passes overall. Its optional **Blocked executables** check fails because the program opens the apps the user chose, which Windows in S mode restricts. [Optional checks do not count for the Store](https://learn.microsoft.com/windows/uwp/debug-test-perf/windows-desktop-bridge-app-tests).

On a Windows PC with the Windows SDK, `msix.ps1` takes the same values and writes to `out\store`.

The version comes from `AssemblyVersion` in `src\Program.cs`. The fourth part must stay 0, which the Store reserves, and each submission needs a higher version. ([source](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/app-package-requirements))

## Submission pages

| Page | What to enter |
|---|---|
| Pricing and availability | Free, all markets |
| Properties | Category **Utilities & tools**. Personal information: **Yes**. Privacy policy: `https://github.com/thalissonbarbosas/thumbhop-desk/blob/main/docs/privacy.md` |
| Properties, support | Website: the repository. Support contact: its issues page |
| Age ratings | Answer the questionnaire yourself. The publisher name and email go to IARC |
| Packages | The `.msix`, for Windows Desktop only |
| Store listings | Description, and at least one PNG screenshot of 1366 x 768 or more. Four are recommended |
| Submission options | The two texts below |

A privacy policy is mandatory for desktop programs ([policy 10.5.1](https://learn.microsoft.com/windows/apps/publish/store-policies#105-personal-information)). Say in the description that it needs an Xbox controller and Windows 11 ([policy 10.1.1](https://learn.microsoft.com/windows/apps/publish/store-policies#101-distinct-function--value-accurate-representation)).

Take new screenshots of the Settings tab: `settings.png` shows the updater, which the Store version does not have.

### Why it needs `runFullTrust`

> ThumbHop Desk is a .NET Framework (WPF) desktop program that controls Windows with a gamepad. It needs full trust to read controllers in the background through Raw Input, send keyboard and mouse input to other programs with SendInput, bring other windows to the front and open the apps the user chose. It runs as the current user, never asks for administrator rights and makes no network connections.

### Notes for certification

> Needs an Xbox controller. Hold View for the quick menu; hold View and Menu for one second for mouse mode. Without a controller, the settings window works with a keyboard and mouse. The program stays next to the clock after the window closes; right-click its icon to quit. "Start with Windows" is off until the user turns it on. While the quick menu is over a game in exclusive full screen, the program suspends that game and resumes it when the menu closes. This can be turned off in the Settings tab and never happens while a known anti-cheat is running.

## Known risk

Pausing a game uses `NtCreateProcessStateChange` and `NtChangeProcessState`, which Microsoft does not document. [Policy 10.2.8](https://learn.microsoft.com/windows/apps/publish/store-policies#102-security) forbids undocumented APIs to change the user's Windows experience, so certification may ask to remove the pause from the Store version.

## Moving from the GitHub version

Turn off "Start with Windows" in the GitHub version, quit it and delete it before installing the Store version. Only one copy runs at a time, and the Store version cannot remove the startup entry of the other.
