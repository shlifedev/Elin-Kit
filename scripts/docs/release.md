# Installation, distribution and versions

## Install locally

```powershell
pwsh scripts/Build.ps1 -Install
```

The installer copies `scripts/out/ElinDevTools.dll` and the package files to `<game>\Package\ElinDevTools`. If the game has mapped the DLL, the installer moves that copy to `%LOCALAPPDATA%\ElinDevTools\backup\ElinDevTools-loaded-<timestamp>.dll` before installing the replacement. Restart the game to pick up the new build.

`reserved-keys.txt` lists keys reserved on the machine. The installer preserves an existing file. Check `<game>\BepInEx\LogOutput.log` for the plugin load and readiness lines. An example from the reference build:

```text
[Info   :   BepInEx] Loading [Elin Kit 2.0.0]
[Info   :  Elin Kit] READY  pages=38  commands=148  catalogs=48  built-for=EA 23.362 Patch 1
```

Launch via Steam (`steam://rungameid/2135150`). On the development installation, `-dev` used the function keys for debugging, so the shortcut reported in the log was `BackQuote`.

## Package a release

From the repository root, run `pwsh scripts/Pack.ps1`. It builds the current source and checks game API compatibility before producing both outputs.

| Purpose | Path |
|---|---|
| Workshop content folder | `dist/ElinDevTools/` |
| Manual-install ZIP | `scripts/out/ElinDevTools-<package version>-for-<game version>.zip` |

The payload contains `ElinDevTools.dll`, `package.xml`, `preview.jpg`, `USAGE.md` and `flag-icons-LICENSE.txt`. Translations and flag images are embedded in the DLL. When adding a shipped file, update the source in `package/` and the file list in `scripts/Pack.ps1`. To repackage a verified binary, pass `-Dll <path>`. Manual installation uses the extracted `ElinDevTools` folder under the game's `Package/` directory.

## Steam Workshop

A future uploader can use `dist/ElinDevTools/` as its content folder and its `preview.jpg` as the preview after packing succeeds. The current scripts prepare local files.

For the in-game uploader, place the finished package under `Package/`, open the mod list on the title screen, select the local mod and choose **Publish**. The uploader takes the entire mod directory. Before publishing, check its contents for local configuration and review the title, author, description and visibility in `package/package.xml`. The package ID is `ElinKit`. Publishing through the game with the same account and package ID updates the existing entry.

## Versioning

Elin reads `<version>` in `package/package.xml` as the target game version. Use `0.23.362` for EA 23.362 Patch 1. The isolated player skipped a package marked `0.1.0` as intended for an older game. Update this field when the supported game version changes.

The plugin version is declared in `src/Lab.cs` with `[BepInPlugin("local.elin.devtools", "Elin Kit", "2.0.0")]`.

| Change | Example plugin version |
|---|---|
| Game compatibility or bug fix | 2.0.0 → 2.0.1 |
| New feature or screen | 2.0.1 → 2.1.0 |
| Replacement of the UI or command model | 2.x → 3.0.0 |

`Build.ps1` generates `scripts/out/BuildInfo.g.cs` with the game version string, `Elin.dll` MVID and build time. The Settings & mods page displays the game version and diagnostics.

## Before release

1. Run `pwsh scripts/Build.ps1` and check for warnings.
2. Run `pwsh scripts/ApiCheck.ps1` and resolve any problems.
3. Require `PASS` from `pwsh scripts/qa/Verify.ps1`.
4. Run `pwsh scripts/qa/UiShots.ps1 -Script scripts/qa/scenarios/update-smoke.txt -Keep`. Check the self-test and open the captures.
5. Check `package/USAGE.md` against player-visible behavior. Record what you tested in `scripts/docs/VERIFICATION.md`.
6. After UI changes, refresh `scripts/docs/preview.png` from a representative capture.
7. Install and complete the live checks in step 7 of the [game update guide](game-update.md).

## Rollback or removal

The historical 1.0.0 form-based DLL was backed up at `%LOCALAPPDATA%\ElinDevTools\backup\ElinDevTools-1.0.0.dll`. Installer backups in the same directory use `ElinDevTools-loaded-*.dll` or `ElinDevTools-2.0.0-loaded-*.dll`. Removing `<game>\Package\ElinDevTools` uninstalls the mod. Experiment save slots and `ElinDevTools/sandboxes` remain in the user data directory.
