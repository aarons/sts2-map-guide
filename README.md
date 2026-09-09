# Map Guide | 地图指南

This Slay the Spire 2 mod generates a preview of encounters available for each path on the map. It's helpful for deciding which path you prefer to go up on the spire without having to scroll the path to count up encounter types.

## Path Guide

Hover over a normal map node to see the maximum number of unknown, merchant, treasure, rest, enemy, and elite encounters available along routes starting at that node. Counts include the hovered node's own encounter.

Click entries in the in-game map legend to select which encounter types the guide shows. A dot marks each selected entry; click it again to deselect it. Multiple types can be selected. With nothing selected, the guide shows all encounter types, subject to the zero-count setting below. By default, if none of the selected types occur at or ahead of the hovered node, the guide is hidden. Selections remain while closing and reopening the same map screen and reset when that screen is destroyed. The legend’s existing hover highlights still work.

Each encounter type is maximized independently. For example, the displayed elite maximum and rest maximum may come from different routes after a branch.

Counts appear in gold with a dark outline when they tie for the highest count of that encounter type among all nodes in the same map row. For example, elite counts of 1, 2, 2 highlight both 2s. Comparisons include all branches in that row, regardless of whether they are still reachable from the player's current position. A sole node or a row where every count ties also highlights its nonzero maximums.

The preview uses the game's own room symbols, parchment legend background, and font. Rows follow the legend order: unknown, merchant, treasure, rest, enemy, elite. Symbols render at 35 UI units with right-aligned counts on a 128 UI-unit-wide parchment whose height adjusts to the number of visible rows (240 UI units for all six). By default, zero-count rows are hidden, including the entire preview if every count is zero.

The guide sits 96 map-local UI units to the right of the node, so cursor clearance scales with the game's UI rather than monitor pixels. It switches to the left near the right edge and stays within the viewport while scrolling or resizing.

The preview uses the game's existing node focus behavior, so it works with mouse and controller navigation. It ignores mouse input, allowing map clicks to pass through.

## Settings

Click the gear at the bottom-right of the map legend to open Map Guide settings. Choose **Hide zeroes** (the default) or **Show zeroes**. Each choice illustrates the same sample route using the actual guide renderer, so you can compare the compact guide with the full list of counts. The selected choice has a gold border.

Changes apply immediately and save automatically across maps, runs, and game restarts. Showing zeroes retains zero-count rows for the encounter types allowed by your legend selections, even when all selected counts are zero. Zeroes stay blue and are never highlighted as row maximums. Close the menu with **Done** or **Escape**. Settings are stored separately from run saves in `user://map_guide.cfg` (the game's user-data directory).

The settings menu follows the game's language setting, including language changes while the map screen exists. All 14 game locales are supported: English, Simplified Chinese, French, German, Italian, Japanese, Korean, Polish, Brazilian Portuguese, Russian, Spanish (Spain and Latin America), Thai, and Turkish. Unsupported languages and missing translations fall back to English. Labels and tooltips use the game's font substitution for the selected language.

## Maintaining Translations

Player-facing settings text lives in UTF-8 JSON files under `localization/`, named with the game's language codes: `deu`, `eng`, `esp`, `fra`, `ita`, `jpn`, `kor`, `pol`, `ptb`, `rus`, `spa`, `tha`, `tur`, and `zhs`. Both Spanish variants currently share the same wording. Each file maps the same stable keys (such as `settings.done`) to translated text. The title key is shared by the menu heading, window title, and gear tooltip.

During development, update `localization/eng.json` as the authoritative wording. To add a setting, add its English keys and look them up in `RefreshLocalization` in `MapGuideSettingsMenu.cs`. Once behavior and English wording are tested, update the other locales:

```sh
./update-localizations.sh
# Optional context to help interpret this release's wording changes:
./update-localizations.sh --context "Zero counts now respect the selected encounter types."
```

This requires Python 3 and an installed, authenticated [Codex CLI](https://learn.chatgpt.com/docs/non-interactive-mode). The script runs `codex exec` sequentially in a fresh session for each non-English JSON file, using your configured model (or `--model MODEL`) and the workspace-write sandbox. Each prompt supplies a mod overview, points to the README, implementation, and English Git history, and asks Codex to review all values against current English, including wording changes that leave keys unchanged. Each run is instructed to edit only its target locale and preserve good existing translations.

The script finishes by running the validator below. Codex or validation failures return a nonzero exit status; edits already made remain available for review and a rerun. Review `git diff -- localization/` and check the translations in-game before running `./package.sh` or `./release.sh`. Matching keys checks completeness, not translation quality or whether wording is current. Translation generation is an explicit release-preparation step; packaging and release run validation automatically without invoking Codex.

To add another language, copy `eng.json` to a file named with the game's language code and translate the values without changing the keys. New JSON files are automatically embedded in `MapGuide.dll` when built; no extra installed files or `.pck` are needed. Rebuild and restart the game to load translation edits.

Run the translation check before building:

```sh
python3 scripts/validate_localization.py
```

This checks coverage of all 14 game locales, JSON syntax, duplicate keys, empty values, matching keys across languages, and the menu's translation lookups. Update `SUPPORTED_LANGUAGES` in the validator when the game adds a language. Missing or blank translated values fall back to English at runtime, but the check flags them so releases can ship complete translations.

For an in-game check, open the map settings in each supported language, including the gear and option tooltips. Switch languages and reopen the same map's settings to check refreshed text and fonts. Check for missing glyphs or clipped text and confirm both choices, saved preferences, and closing with Done/Escape still work.

## Map Terminology

- **Node** (game code: `MapPoint`): a location on the map with an encounter type.
- **Row** (`coord.row`): a horizontal level of nodes. Use "same row" when comparing choices; "depth" and "elevation" are unnecessary here.
- **Column** (`coord.col`): a node's horizontal position. Query map dimensions rather than assuming a fixed maximum width.
- **Path** or **route**: a sequence of connected nodes traveled upward toward the boss. **Path length** is the number of connections traversed; say "encounters remaining" when counting encounters instead.
- **Ahead / above**: toward the boss. In code, `Children` are the next connected nodes, and **descendants** are nodes reachable by continuing forward.
- **Behind / below**: toward the start. In code, `parents` are the preceding connected nodes, and **ancestors** are nodes connected farther back.
- **Row maximum**: the highest remaining count for one encounter type among nodes in the same row, including ties.

The game API also uses `GetRowCount()`, `GetColumnCount()`, `GetPointsInRow()`, `IsInTheSameRow()`, `GetFirstCommonDescendant()`, and `GetCommonAncestor()`. Parent/child describes travel direction even though the map is drawn growing upward. Prefer "ahead" and "behind" in player-facing text to avoid ambiguity about upstream/downstream.

## Development Setup

Requirements:

- Slay the Spire 2 installed through Steam
- [.NET SDK 9](https://dotnet.microsoft.com/download/dotnet/9.0)

Build and install the mod into the standard local Steam installation:

```sh
./install.sh
```

The script requires the .NET 9 SDK. It locates the standard Steam installation, compiles `MapGuide.dll`, and copies it with `MapGuide.json` to the game's local `mods/MapGuide` directory. Restart the game after installing.

If Steam or the game uses a nonstandard location, pass an MSBuild property to the script. For example:

```sh
./install.sh -p:Sts2Path="/path/to/Slay the Spire 2"
```

You can similarly override `Sts2DataDir` or `ModsPath`.

To test your Steam Workshop subscription, remove the local development installation:

```sh
./install.sh --uninstall
```

This removes the local `mods/MapGuide` folder and any old `mods/Pathfinder` folder from before the rename. It leaves other mods and Workshop downloads untouched and does not build the project. The .NET SDK is still required to resolve the installation path. The same `Sts2Path` and `ModsPath` overrides work with `--uninstall`. Restart the game afterward; run `./install.sh` again to return to the development build.

Map Guide is a code-only informational mod. It does not require Harmony, BaseLib, or a Godot `.pck`. It discovers map points through Godot's scene tree and uses their public focus signals.

The internal mod ID, assembly, and file names use `MapGuide`. The in-game display name is `Map Guide`, and the Workshop title is `Map Guide | 地图指南`.

## Steam Workshop Packaging

Build a release package with the same prerequisites as the development setup, plus Python 3 for ZIP archiving:

```sh
./package.sh
```

For a nonstandard game installation, use `./package.sh -p:Sts2Path="/path/to/Slay the Spire 2"` or override `Sts2DataDir`. The script builds Release without installing into the local game directory or uploading to Steam.

The uploader workspace is `workshop/`:

```text
workshop/
  workshop.json      # Editable Workshop listing metadata
  image.png          # Add your Workshop thumbnail (less than 1 MB)
  content/           # Generated by package.sh; do not edit by hand
    MapGuide.dll
    MapGuide.json
  previews/          # Optional additional images, each less than 1 MB
  mod_id.txt         # Created by the uploader; preserve for future updates
```

Edit `workshop/workshop.json` to set the description, tags, visibility, and release change note. Visibility starts as `private`. The in-game metadata and mod version remain in the root `MapGuide.json`; packaging copies that file unchanged.

Each successful package build replaces only `workshop/content/`. Listing metadata, images, and the uploader's `mod_id.txt` are preserved. Generated content is excluded from Git.

Packaging saves the previous package and the new build in the root `archive/` folder before replacing `workshop/content/`. ZIP names use the version from each package's `MapGuide.json`, for example `archive/MapGuide-v0.1.1.zip`. Each ZIP contains `MapGuide.dll` and `MapGuide.json`. Identical packages reuse their existing archive; different builds with the same version get numbered suffixes (`MapGuide-v0.1.1-2.zip`, and so on) so earlier builds are never overwritten. The entire `archive/` folder is excluded from Git.

To release from macOS ARM64, place the entire extracted [Mega Crit uploader](https://github.com/megacrit/sts2-mod-uploader) folder at `references/ModUploader-osx-arm64/`, including `ModUploader`, `libsteam_api.dylib`, and `steam_appid.txt`. The `references/` directory is ignored by Git; no system PATH installation is needed.

With Steam running and signed in to the publishing account, run from this project:

```sh
./release.sh
```

This checks for the uploader and `workshop/image.png`, runs `package.sh`, and uploads only after packaging succeeds. It uses the visibility in `workshop/workshop.json` (currently `private`) and preserves `workshop/mod_id.txt` for updates. Build overrides can be passed through, for example `./release.sh -p:Sts2Path="/path/to/Slay the Spire 2"`. Use `./package.sh` alone when you only want to build without uploading. Uploader logs are written to `references/ModUploader-osx-arm64/mod-uploader.log`.

The install, package, and release scripts remove Finder's hidden `workshop/previews/.DS_Store`, because the uploader treats every file in `previews/` as an image. Keep only preview images in that folder. Removing a previously uploaded preview file locally removes it from the listing on the next upload.

For a manual upload, run from the uploader directory on macOS:

```sh
./ModUploader upload -w /absolute/path/to/your-checkout/workshop
```

On Windows, use `ModUploader.exe` instead. Before each update, update the version in `MapGuide.json`, edit `changeNote` in `workshop/workshop.json`, and run `./package.sh` again. Keep `mod_id.txt` so the uploader updates the existing Workshop item.
