# ThumbHop Desk

Windows 11 gamepad launcher in C# for the .NET Framework that ships with Windows: no SDK, no NuGet, built with `csc.exe` by `build.ps1`. Sibling of ThumbHop for Android. See `README.md` for the shortcuts.

## Tests

- `./build.ps1` compiles `tests/Tests.cs`, runs it, and only then builds `out/ThumbHopDesk.exe`. It must pass before every commit; it only runs on Windows.
- Logic goes in classes under `src/` that do not touch WPF (`Config`, `Engine`, `PadReader`, `Updater`, `Strings`), so `tests/Tests.cs` can call them. Every new rule or fix gets a check there with the expected value written by hand.
- A bug fix starts with a check that fails.
- A new string needs its English, Portuguese and Spanish text in `src/Strings.cs`; the tests fail when one is missing.
- Colors come from `Theme` in `src/Ui.cs`; no hex literals in other files, except the logo paths.

## Practices

- Smallest diff that keeps the design clean; follow the layout of `src/`.
- No code comments: a name or a smaller method carries the meaning, the reason goes in the PR body.
- The program writes only to `%APPDATA%\ThumbHop Desk` and reads no network except the update check against GitHub releases.
- No dependency for a few lines of code.

## Git, CI and releases

- Base `main`; branches `feature/<slug>`, `bugfix/<slug>`, `fix/<slug>` or `chore/<slug>`, kebab-case, never `claude`.
- Conventional commits, one concern each, no `Co-Authored-By`, never `--no-verify`.
- One PR per concern, squash merge only on Thalisson's go.
- CI runs only by hand: `gh workflow run ci.yml --ref <branch>`. Never add a push or PR trigger.
- A release is a PR that bumps `AssemblyVersion` in `src/Program.cs` and adds the `CHANGELOG.md` section, then `release.ps1` on Windows builds the `.exe`, `SHA256SUMS` and `notes.md` for the `vX.Y.Z` GitHub release.
