# Map Guide | 地图指南

Map Guide is a Slay the Spire 2 mod that previews encounter counts along map routes, helping you choose a path without scrolling ahead to count encounters.

## Path Guide

Hover over a map node to see the maximum number of each encounter type available along routes starting there, including the hovered node itself. Each type is maximized independently: the elite and rest maximums may come from different routes after a branch.

Gold counts mark the highest count for that encounter type among nodes in the same row, including ties. This comparison includes all branches in the row, even those no longer reachable from your position. Zeroes are never highlighted.

Click encounter types in the map legend to filter the guide; with nothing selected, all types are shown. Selections last for the current map screen, including closing and reopening it. By default, zero-count rows are hidden, and the guide disappears when no displayed type has encounters remaining.

The guide uses the game's room symbols and visual style, stays within the viewport, and supports both mouse and controller navigation. Map clicks pass through it.

## Settings

Open settings with the gear in the map legend to choose **Hide zeroes** (the default) or **Show zeroes**. Showing zeroes keeps all selected encounter types visible, even when their counts are zero. Changes apply immediately and persist across maps, runs, and restarts, separately from run saves.

The settings menu follows the game's language setting and supports all 14 game locales, with English as the fallback for unsupported languages or missing translations.

## Maintaining Translations

In-game settings text lives in `localization/`. Treat `localization/eng.json` as the source for keys and wording. After testing English changes, update the other locales:

```sh
./update-localizations.sh
# Optional context for wording changes:
./update-localizations.sh --context "Zero counts now respect the selected encounter types."
```

The script requires Python 3 and an installed, authenticated Codex CLI. It reviews each non-English file in a separate Codex session, using your configured model unless overridden with `--model MODEL`, then validates the results. Edits remain in the working tree for review, including after a failure.

Review `git diff -- localization/` and check wording, fonts, and layout in-game before release. Validation catches structural problems and missing translations, but cannot establish translation quality or whether wording is current. Packaging and release validate translations automatically; they do not generate them. To validate separately:

```sh
python3 scripts/validate_localization.py
```

`supported-languages.json` defines the supported locales and maps game codes to Steam codes. In particular, `esp` is Latin American Spanish (`latam`) and `spa` is Castilian Spanish (`spanish`). When adding a game locale, update the catalog and both validators' expected locale counts. Translation files are embedded in the DLL, so rebuild and restart the game to load edits.

## Map Terminology

- **Node**: a map location with an encounter type (`MapPoint` in game code).
- **Row / column**: a node's vertical level / horizontal position.
- **Path / route**: connected nodes traveled toward the boss. “Encounters remaining” counts encounters; “path length” counts connections.
- **Ahead / behind**: toward the boss / toward the start. In code, children and descendants are ahead; parents and ancestors are behind.
- **Row maximum**: the highest remaining count for one encounter type among nodes in the same row, including ties.

Prefer “ahead” and “behind” in player-facing text to avoid ambiguity about map direction.

## Development Setup

Requires a Steam installation of Slay the Spire 2 and the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```sh
./install.sh
```

This builds and installs the mod in the game's local `mods/MapGuide` directory. Restart the game to load it. For a nonstandard installation, pass an MSBuild override:

```sh
./install.sh -p:Sts2Path="/path/to/Slay the Spire 2"
```

`Sts2DataDir` and `ModsPath` can also be overridden. To test a Workshop subscription, remove the local development copy and restart:

```sh
./install.sh --uninstall
```

Uninstall also removes the legacy `mods/Pathfinder` copy, leaving other mods and Workshop downloads untouched. It still requires the SDK to resolve paths. Run `./install.sh` again to return to the development build.

Map Guide is a code-only informational mod using Godot's scene tree and public node focus signals. It requires no Harmony, BaseLib, or Godot `.pck`. Its internal ID and file names use `MapGuide`.

## Steam Workshop Packaging

Packaging requires the development prerequisites plus Python 3:

```sh
./package.sh
```

This validates in-game translations and builds a Release package in `workshop/content/` without installing or uploading it. Previous and new packages are saved as versioned ZIPs in `archive/`; different builds with the same version are preserved. Both generated directories are excluded from Git.

The `workshop/` folder is the uploader workspace:

- `workshop.json`: listing text, tags, visibility, and `changeNote`. The mod version and in-game metadata come from the root `MapGuide.json`.
- `image.png` and `previews/`: thumbnail and optional preview images, each less than 1 MB. Keep only images in `previews/`; deleting a previously uploaded preview removes it from the listing on the next upload.
- `content/`: generated mod files; replaced by packaging.
- `mod_id.txt`: created by the uploader. Preserve it to update the existing Workshop item.
- `localizations/`: separate listing translations, currently for offline preparation only.

Packaging preserves listing metadata, images, and the item ID.

For releases from macOS ARM64, extract the entire [Mega Crit uploader](https://github.com/megacrit/sts2-mod-uploader) folder to `references/ModUploader-osx-arm64/`. With Steam running and signed in to the publishing account:

```sh
./release.sh
```

This checks the uploader and thumbnail, validates Workshop translations, packages the mod, and uploads using the visibility in `workshop/workshop.json`. Before each update, update the version in `MapGuide.json` and the listing's `changeNote`. Both package and release accept the same game-path build overrides as install.

For a manual upload, run `./package.sh` first, then run from the uploader directory (use `ModUploader.exe` on Windows):

```sh
./ModUploader upload -w /absolute/path/to/your-checkout/workshop
```

## Workshop Listing Translations (First Pass)

Workshop titles and descriptions are separate from in-game settings text. They live in `workshop/localizations/<steam-language>.json`, with `title` and `description` fields. Use `english.json` as the source; English and Simplified Chinese are prepared, with the other 12 translations pending. `update-localizations.sh` only updates in-game text.

**Localized uploads are not enabled yet.** The content uploader still submits the bilingual listing in `workshop.json`; editing the separate translation files does not change the live listing.

The offline tool requires only .NET 9, with no game installation or Steam connection:

```sh
dotnet run --project tools/WorkshopLocalization -- validate
dotnet run --project tools/WorkshopLocalization -- dry-run --language schinese
# Require every supported language once translations are complete:
dotnet run --project tools/WorkshopLocalization -- validate --require-all
```

Validation checks supported languages, file structure, and Steam's text limits. Missing translations are reported and become errors with `--require-all`. Both commands validate every listing file and accept `--workspace` for another Workshop folder.

`dry-run` requires an existing item ID in `mod_id.txt` and prints the proposed text update without contacting Steam or writing files. It does not verify ownership or compare against the live listing. `validate` allows the item ID to be absent before a first release.

Remaining work includes the other translations, verified and resumable Steam submissions with backups, and release integration. When enabling uploads, English should become the shared source for both listing upload paths so they cannot overwrite it with different text.

Run the offline tool's regression checks with:

```sh
python3 -m unittest discover -s tests -v
```
