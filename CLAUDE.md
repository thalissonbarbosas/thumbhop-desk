# ThumbHop Desk

Windows 11 gamepad launcher in C# for the .NET Framework that ships with Windows: no SDK, no NuGet, built with `csc.exe` by `build.ps1`. Sibling of ThumbHop for Android. See `docs/guide.md` for the shortcuts, the limits and the build.

## Tests

- `./build.ps1` compiles `tests/Tests.cs`, runs it, and only then builds `out/ThumbHopDesk.exe`. It must pass before every commit; it only runs on Windows.
- `tests/Tests.cs` drives `Engine` with simulated controller reports and checks the parsing in `Updater`; nothing is sent to Windows. Keep new logic in classes that do not touch WPF so it can be checked there. Every new rule or fix gets a check with the expected value written by hand.
- A bug fix starts with a check that fails.
- A new string needs its English, Portuguese and Spanish text in `src/Strings.cs`; no test checks this.
- Colors come from `Theme` in `src/Ui.cs`; do not add hex literals to other files.

## Practices

- Smallest diff that keeps the design clean; follow the layout of `src/`.
- No code comments: a name or a smaller method carries the meaning, the reason goes in the PR body.
- Settings live in `%APPDATA%\ThumbHop Desk`, and "Start with Windows" is a key under `HKCU`, or the `startupTask` of the manifest when `Store.Packaged`. No network except the updater against GitHub releases, and none at all when packaged.
- No dependency for a few lines of code.

## Git, CI and releases

- Base `main`; branches `feature/<slug>`, `bugfix/<slug>`, `fix/<slug>` or `chore/<slug>`, kebab-case, never `claude`.
- Conventional commits, one concern each, no `Co-Authored-By`, never `--no-verify`.
- One PR per concern, squash merge only on Thalisson's go.
- CI runs only by hand: `gh workflow run ci.yml --ref <branch>`. Never add a push or PR trigger.
- A release is a PR that bumps `AssemblyVersion` in `src/Program.cs` and adds the `CHANGELOG.md` section, then `gh workflow run release.yml --ref main` runs `release.ps1` and keeps the `.exe`, `SHA256SUMS` and `notes.md` as an artifact. Check the hash, then publish them as the `vX.Y.Z` GitHub release.
- The Store package comes from `gh workflow run msix.yml`, which runs `msix.ps1` and proves the result with `tests/msix.ps1`. See `docs/microsoft-store.md`. Only Thalisson submits it.
