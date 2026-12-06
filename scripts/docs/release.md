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

The payload contains `ElinDevTools.dll`, `package.xml`, `preview.jpg`, `USAGE.md` and `flag-icons-LICENSE.txt`. Translations and flag images are embedded in the DLL. When adding a shipped file, update the source in `package/` and `Get-WorkshopPackageFiles` in `scripts/Common.ps1`. To repackage a verified binary, pass `-Dll <path>`. Manual installation uses the extracted `ElinDevTools` folder under the game's `Package/` directory.

## Steam Workshop

Work on `dev` and merge a pull request into `main`. Each push to `main` triggers **Publish to Steam Workshop** on a GitHub-hosted Windows runner. It downloads the Windows version of Elin from Steam (app `2135150`), builds from the merged commit, runs the package API checks and updates the configured item with the contents of `dist/ElinDevTools/`. The change note is the newest `CHANGELOG.md` section followed by the short commit SHA; see [Release notes](#release-notes). The workflow preserves the existing Workshop thumbnail, title, tags, description and visibility. Update the listing thumbnail through Elin when it changes. Local builds and pushes to `dev` do not publish.

### One-time setup

1. Use a Steam account that owns Elin and the Workshop item. If the item already exists, copy its numeric ID from its Steam Community URL (`?id=…`). For a new item, use Elin’s **Publish** menu once so the game records the `ElinKit` package ID as a Workshop tag. Place the clean, verified package under the game's `Package/` directory, review its contents, title, author, description and visibility, and accept the Steam Workshop agreement. You can use a private or unlisted item to test the first update.
2. Install Valve's Windows SteamCMD in a separate directory outside the repository. From that directory, run `.\steamcmd.exe +login YOUR_STEAM_LOGIN`. Enter the password and Steam Guard code at the Steam prompt, type `info`, then `quit`. Verify that `.\steamcmd.exe +login YOUR_STEAM_LOGIN +quit` succeeds without prompting again. Use the resulting SteamCMD `config/config.vdf` for the secret below.
3. In GitHub **Settings → Environments → steam-workshop**, configure the following values. The environment allows deployment from the `main` branch.

| Type | Name | Value |
|---|---|---|
| Environment variable | `WORKSHOP_ITEM_ID` | Existing item's numeric ID. Elin's app ID is already set in the workflow. |
| Environment variable | `STEAM_USERNAME` | Account login name used by SteamCMD |
| Environment secret | `STEAM_CONFIG_VDF_BASE64` | Base64 of the authenticated SteamCMD `config/config.vdf` |

From the SteamCMD directory, the GitHub CLI can set the secret directly without printing it or creating a second copy on disk:

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes((Resolve-Path 'config/config.vdf').Path)) |
    gh secret set STEAM_CONFIG_VDF_BASE64 --repo shlifedev/Elin-Kit --env steam-workshop
```

The config contains a login token. Keep it out of Git, build artifacts and support messages. If Steam expires or revokes the session, repeat the login and replace the secret. A run that starts before setup is complete reports which settings to configure. After setup, use **Actions → Publish to Steam Workshop → Run workflow → main** to retry the current commit. The upload step checks that the commit is still the tip of `main`.

Valve documents `workshop_build_item` for **testing**. Confirm the end-to-end update on the intended item and verify the installed mod from a subscription before relying on this unattended publishing route. [Workshop upload behavior](https://partner.steamgames.com/doc/features/workshop/implementation#SteamCmd) · [SteamCMD authentication for CI](https://partner.steamgames.com/doc/sdk/uploading#using_steampipe_in_a_ci_environment)

## Release notes

`CHANGELOG.md` at the repository root records player-facing changes, newest first. Every publish sends its newest section to Steam as the change note, which players read on the item's **Change Notes** tab. Write it in English, like the Workshop listing.

```markdown
## 2.1.0 - 2026-12-06

### Cheats
- **Medals**: collect the hidden medals of the current map.
```

- Start each section with `## <plugin version> - <yyyy-mm-dd>`. The version must equal the one in `src/Lab.cs`, so bump both together. `Pack.ps1` and the publish workflow stop otherwise.
- `Get-ReleaseNotes` in `scripts/Common.ps1` converts `- ` bullets, `### ` subheadings, `**bold**` and `` `code` `` to Steam BBCode. Double quotes become single quotes and backslashes become slashes because SteamCMD reads the note from a quoted VDF value. The note must stay under 7,500 characters.
- `pwsh scripts/Pack.ps1` writes the converted note to `scripts/out/changenote.txt` for review.
- Every push to `main` publishes, so a merge without a new section repeats the previous note with a new build line. Steam keeps each change note; the item owner can edit or delete one on the Change Notes tab.

Add the entry on `dev` with the change, or collect the entries before the pull request into `main`.

## Versioning

Elin reads `<version>` in `package/package.xml` as the target game version. Use `0.23.362` for EA 23.362 Patch 1. The isolated player skipped a package marked `0.1.0` as intended for an older game. Update this field when the supported game version changes.

The plugin version is declared in `src/Lab.cs` with `[BepInPlugin("local.elin.devtools", "Elin Kit", "2.1.0")]`. Each version needs a matching `CHANGELOG.md` section.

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
5. Check `package/USAGE.md` against player-visible behavior and write the `CHANGELOG.md` section for the new version. Record what you tested in `scripts/docs/VERIFICATION.md`.
6. After UI changes, refresh `scripts/docs/preview.png` from a representative capture.
7. Install and complete the live checks in step 7 of the [game update guide](game-update.md).

## Rollback or removal

The historical 1.0.0 form-based DLL was backed up at `%LOCALAPPDATA%\ElinDevTools\backup\ElinDevTools-1.0.0.dll`. Installer backups in the same directory use `ElinDevTools-loaded-*.dll` or `ElinDevTools-2.0.0-loaded-*.dll`. Removing `<game>\Package\ElinDevTools` uninstalls the mod. Experiment save slots and `ElinDevTools/sandboxes` remain in the user data directory.
