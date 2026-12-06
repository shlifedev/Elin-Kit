# Elin Kit contributor instructions

Elin Kit is a multilingual in-game editor for Elin. It lets players edit items, characters and terrain, and experiment on copies of their saves. These instructions apply to contributors and agents.

| Document | Contents |
|---|---|
| `scripts/docs/game-update.md` | Start here after a game update. |
| `scripts/docs/architecture.md` | Source layout, commands, catalogs, pages, input ownership and save protection |
| `scripts/docs/ui-guidelines.md` | UI conventions and widgets |
| `scripts/docs/qa.md` | Isolated player, step syntax and test limitations |
| `scripts/docs/release.md` | Installation, distribution, versioning and release notes |
| `CHANGELOG.md` | Player-facing changes per version; the newest section becomes the Steam Workshop change note |

## Layout

```text
src/       C# mod source, embedded translations and flags
package/   Package metadata, preview.jpg, player guide and license
scripts/   Build, installation, packaging, QA, developer docs and touchpoints.json
dist/      Generated Workshop content in ElinDevTools/ (ignored by Git)
work/      Local scratch files (ignored by Git)
```

Keep drafts, candidate images and one-off conversions in a task-specific directory under `work/`, such as `work/workshop-logos/`. Promote selected files to `src/assets/` or `package/`. Build and QA scripts must work in a clean checkout without `work/`.

The game's `DevTools.Source` directory contains a historical copy. Edit the sources in this repository.

## Commands

Run from the repository root with PowerShell 7 and the .NET SDK.

```powershell
pwsh scripts/Build.ps1              # Compile to scripts/out/ElinDevTools.dll
pwsh scripts/ApiCheck.ps1           # Check the built DLL against the installed game
pwsh scripts/qa/Verify.ps1          # Command and save isolation tests; expect PASS
pwsh scripts/qa/UiShots.ps1 -Script scripts/qa/scenarios/update-smoke.txt -Keep
pwsh scripts/Build.ps1 -Install     # Build and install in the game's Package/ElinDevTools
pwsh scripts/Pack.ps1               # Build dist/ElinDevTools/ and a ZIP in scripts/out/
```

The scripts look for Elin in the Steam libraries. Override the location with `-GameRoot`, the `ELIN_ROOT` environment variable, or an `elin.local.json` file at the repository root containing `{"gameRoot":"..."}`.

## Repository language

Use English for the README, contributor instructions, developer documentation, verification records, packaged guides, code comments, developer tooling and Git history. Use English ASCII names for files and directories, including shipped files. Use English for identifiers, command IDs, scenario and script names, configuration keys, branches and commit messages. When renaming a path or identifier, search for its callers and documentation and update them together.

The mod is multilingual. Korean is the source language for in-game text, command results and validation messages. Existing translation keys and saved scenario values are part of the compatibility contract. Preserve exact localized strings where a translation, fixture or assertion depends on them.

## Save safety

- Test only on save copies in the isolated player under `scripts/qa/`. Never run a test against a player's original save in place.
- Register every command that changes save data with `Cmd(..., writes: true, ...)` so it passes through `RequestWrite`. Inspector and map edits must use the registered command through `Do("command.id", args…)`. Keep the write gate on every path.
- After editing `src/Sandbox*.cs`, run `scripts/qa/Verify.ps1` and require a pass.
- QA folders under `%LOCALAPPDATA%\ElinDevTools\qa-*` and `ui-*` can contain junctions into the game installation. Interrupted runs may leave these attached. Use `Clear-QaRun` from `scripts/qa/QaCommon.ps1` before recursive cleanup.

## Game integration

- Update `scripts/touchpoints.json` whenever you add or change a Harmony target or reflected name.
- The mod must start even if a hook fails. Route input hooks through `PatchInput` and save hooks through `SandboxGuard.Hook` so failures are recorded. Avoid bare `harmony.Patch(AccessTools.Method(...))` calls.
- Decompiled game code in `%LOCALAPPDATA%\ElinDevTools\analysis-*` is for local reference. Keep it out of the repository.
- Only `scripts/Install.ps1` writes to the game installation. Let it handle a DLL locked by a running game.

## Interface

- Choose IDs and values with image grids, illustrated dropdowns, sliders, draggable labels, segmented buttons or map clicks. Reserve text entry for searches and names. The user explicitly rejected the form-based input of version 1.0.
- Keep the compact Unity dark theme, with a base row height of 20 and font size of 12. Scale dimensions through `S()`.
- Build new screens with the widgets documented in `scripts/docs/ui-guidelines.md`. Avoid numeric `GUILayout.TextField` forms.

## Commands and compatibility

Preserve command IDs and argument order. Saved scenarios, the Inspector and `scripts/qa/Steps` depend on them. Introduce a new command ID if you need additional arguments. Return one or a few human-readable lines in the Korean source language. Reject invalid input with a descriptive Korean exception message.

## Before finishing

1. Run `pwsh scripts/Build.ps1` and check for warnings.
2. Run `pwsh scripts/ApiCheck.ps1` and resolve compatibility errors.
3. After command or save changes, require `PASS` from `pwsh scripts/qa/Verify.ps1`.
4. After UI changes, capture the affected screen with `scripts/qa/UiShots.ps1` and open the image. IMGUI layout needs visual inspection.
5. Update `package/USAGE.md` when player-visible behavior changes, and add a line to the newest `CHANGELOG.md` section. A release bumps the version in `src/Lab.cs` and starts a new section with the same version.
6. Report what you ran and what still needs testing. The isolated player cannot reproduce a physical pointer or Korean IME composition. Verify hover, map click targeting, drag and drop, and Korean text entry in a live game.

The user prefers to try working builds early. Once compilation and integration checks pass, install the build, identify outstanding checks and continue verification.
