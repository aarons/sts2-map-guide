# Map Guide | 地图指南

Map Guide is a Slay the Spire 2 mod that previews encounter counts along map routes, helping you choose a path without scrolling ahead to count encounters.

The same DLL supports stable v0.111.1 and public beta v0.115.0.

## Path Guide

Hover over a map node to see the maximum number of each encounter type available along routes starting there, including the hovered node itself. Each type is maximized independently: the elite and rest maximums may come from different routes after a branch.

Highlighted counts mark the highest count for that encounter type among nodes in the same row, including ties. The default color is gold; settings let you change it or turn highlighting off. By default, this comparison includes only accessible destinations and the paths connected to them; unreachable or already visited nodes are not highlighted. Select **All paths** in settings to include all branches in the row. Zeroes are never highlighted.

Choose encounter types under **Encounter filters** in Map Guide settings to filter the guide. All six types are enabled by default. Filters are saved across maps, runs, and restarts, and are independent of Minty or other mods' legend selections. Unchecking every type hides the guide; **Show all encounter types** restores it. By default, zero-count rows are hidden, and the guide disappears when no displayed type has encounters remaining.

The guide uses the game's room symbols and visual style, stays within the viewport, and supports both mouse and controller navigation. Map clicks pass through it.

## Settings

Open settings with the gear in the map legend. Four vertical tabs connect to a shared controls panel, each with an explanation and an illustration, in one window without scrolling. Highlight color opens first, and the window remembers its active tab while the map screen exists. Changes apply immediately and persist separately from run saves.

On the beta, Map Guide copies your existing preferences into the game's account-specific mod storage the first time it finds them. Stable keeps using the original settings file. Later changes stay on the branch where you make them.

- **Highlight color**: The **Enable highlighting** slide toggle sits above the color controls and remembers your chosen color when switched off. Move the hue slider to preview colors in the example and control borders; the adjacent reset button restores gold without changing the toggle. When highlighting is off, counts use ordinary blue and the slider dims.
- **Show zeroes**: Choose **Show zeroes** on the left or **Hide zeroes** (the default) on the right. Side-by-side examples show the same path with missing types displayed as zero or hidden. Your encounter filters still apply on the map.
- **Encounter filters**: Check the encounter types you want to see. A live example adds or removes rows as you toggle types, with a message when every type is off.
- **Compare paths**: Choose **Accessible paths** (the default) or **All paths** above one shared map example. A circled node marks your position, with two reachable destinations (1 and 2 elites ahead) and an unreachable branch (3). Switching modes animates the comparison bracket and includes or excludes the unreachable count: Accessible paths highlights 2; All paths highlights 3. The unreachable route stays faded in both modes, and captions explain the change. Encounter counts still follow the routes connected to the hovered node.

Accessible paths uses the map's own legal next destinations, including Winged Boots and custom movement effects that participate in the game's travel rules. Beyond those destinations it follows normal map connections; it does not simulate future jumps, future relic acquisitions, or spending movement charges. The comparison updates as the map updates its legal destinations.

The settings menu follows the game's language setting and supports all 14 game locales, with English as the fallback for unsupported languages or missing translations.

## Maintaining Translations

In-game settings text lives in `localization/`, with `localization/eng.json` as the source for keys and wording. Workshop titles and descriptions live in `workshop/localizations/`, with `english.json` as their independent source. After testing English changes, review stale translations in both groups:

```sh
./update-localizations.sh
# Optional context for wording changes:
./update-localizations.sh --context "Zero counts now respect the selected encounter types."
# Review every translation, even when its content is current:
./update-localizations.sh --force
# Check validation and freshness without edits or model calls (exit 1 if stale):
./update-localizations.sh --check
```

The script requires Python 3, plus an installed, authenticated Codex CLI when reviews are needed. It reviews each stale non-English file in a separate Codex session, using your configured model unless overridden with `--model MODEL`. Separate in-game and Workshop prompts include their English reference and emphasize natural, easy-to-read language over pedantic or literal phrasing. `--context` supplies extra guidance to pending reviews; combine it with `--force` when that guidance should also apply to current translations.

`localization-review.json` records SHA-256 fingerprints of the English content and translated content after each successful, validated review, including reviews that leave wording unchanged. A file is skipped only when both fingerprints match and validation passes. JSON formatting, key order, escape spelling, and file timestamps do not affect freshness. Changing in-game English only invalidates in-game reviews; changing Workshop English only invalidates Workshop reviews. Editing a translation invalidates that file's review. Missing files or review records require review. The initial records for all 26 non-English files were populated from the current content after the maintainer confirmed the translations were current, without model calls.

Completed reviews are saved individually, allowing failed or interrupted runs to resume. Edits remain in the working tree, including partial edits after a failure. Commit the review record alongside the translations; it records the content accepted as current through automated review or the initial maintainer confirmation, not successful Steam publication. Both English sources are checked before model calls, and a source change during a review stops the run without recording that review.

Review `git diff -- localization/ workshop/localizations/ localization-review.json` and any new files, then check wording, fonts, and layout in-game before release. Validation catches structural problems and missing translations; fingerprints establish which content was reviewed, not translation quality. Packaging requires valid, current review fingerprints for both groups. Release checks the frozen package and rejects changed inputs; neither command invokes the updater. To validate in-game structure separately:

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

For architecture, reusable implementation patterns, and localization notes for future mods, see the [modding reference](documentation/modding-guide.md).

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

## Steam Workshop Workflow

Use these four steps in order:

```sh
./install.sh                 # Validate English keys, build, and install locally for testing.
./package.sh                 # Update translations and freeze a release for review; no upload.
./release.sh --dry-run       # Inspect the prepared release offline.
./release.sh                 # Publish prepared content and all supported listing languages.
```

`install.sh` does not change translations or Workshop files. Set the game's language to English for local testing; the DLL still includes all in-game languages and follows the game's language setting. Installing requires Python 3 for English validation as well as the development prerequisites above.

Edit `localization/eng.json` for in-game text and `workshop/localizations/english.json` for the Workshop title and description. Edit `workshop/settings.json` for shared visibility, change notes, tags, dependencies, content descriptors, and optional game branches. Before a release, update the version in the root `MapGuide.json` and the change note in `settings.json`. Change notes are shared release text and are not automatically translated.

Packaging requires Python 3, .NET 9, the game build dependencies, and the native Steam library from the complete [Mega Crit macOS ARM64 uploader](https://github.com/megacrit/sts2-mod-uploader), extracted to `references/ModUploader-osx-arm64/`. The C# publisher uses a pinned, vendored Steamworks.NET managed library; its provenance and license are in `tools/WorkshopLocalization/vendor/`. The current publishing platform is macOS. The existing item ID in `workshop/mod_id.txt` is required; this workflow updates an existing item and never creates another one.

`package.sh` runs `update-localizations.sh` by default and stops if the update fails. Use `./package.sh --skip-localizations` to skip the update, for example after running `update-localizations.sh` separately with custom options. Additional MSBuild arguments are passed through as before. Packaging still checks all 14 languages in both groups and their review fingerprints before building, even when the update is skipped. It builds the mod without installing it, builds the publisher, and snapshots the listing translations, English manifest, images, native library, and runtime files. It also records hashes of the release inputs and all prepared files. A failed build or detected source change preserves the previous prepared release. Previous and new mod builds are archived as versioned ZIPs in `archive/`, preserving different builds with the same version.

The `workshop/` directory contains editable release sources. Packaging writes all generated review files and the frozen release under the Git-ignored `workshop/generated/` directory:

| Path | Purpose |
| --- | --- |
| `localizations/english.json` | Editable English title and description; the source for translations. |
| `localizations/<steam-language>.json` | Editable translated titles and descriptions. |
| `settings.json` | Editable shared publishing settings and change note. |
| `image.png`, `previews/` | Source thumbnail and preview images, each less than 1 MB. The gallery is shared by all listing languages and follows filename order (`01-legend-a.jpg`, `01-legend-b.jpg`, `02-settings-a.png`, `02-settings-b.png`). Packaging excludes Finder metadata. Removed source previews are removed on the next full or preview-only release; existing video previews are preserved. |
| `mod_id.txt` | Existing Workshop item ID; keep this file. |
| `generated/workshop.json` | Generated English manifest for review. Edit its source files, then package again. |
| `generated/content/` | Generated review copy of the mod DLL and metadata; includes all in-game languages. |
| `generated/prepared/` | Frozen release, including all listing translations and the already-built C# publisher. |
| `.release-state/` | Local publication receipts and backups of returned listing text and metadata. Preserve this for efficient retries; it is separate from translation review fingerprints. |

Review `workshop/generated/workshop.json`, `workshop/generated/content/`, and the translations under `workshop/generated/prepared/localizations/`. Everything under `workshop/generated/` is excluded from Git; edit the source files and package again to refresh it. The checksum and temporary packaging files also live there. Publication receipts remain in `workshop/.release-state/` so they survive replacing generated packages.

After updating from the old layout, run `./package.sh` to create a fresh release under `workshop/generated/`. The old `workshop/workshop.json`, `workshop/content/`, `workshop/prepared/`, and `workshop/.prepared-manifest.sha256` are no longer used and can be removed after preserving any builds you need. Keep `workshop/.release-state/`.

## Publishing and Retrying

**`release.sh` never calls `package.sh`, `update-localizations.sh`, or a build command.** It launches the publisher captured by packaging. Changes to source code, translations, review records, settings, source images, the item ID, or prepared files invalidate the release; package again and review the new snapshot. Changes to the English manifest or content review copy also block release. Both package and release are locked against concurrent runs in this checkout.

With Steam running and signed in to the publishing account:

```sh
./release.sh                           # Shared content plus all 14 listing languages.
./release.sh --language japanese       # Only Japanese title/description; no content upload.
./release.sh --language schinese       # Only Simplified Chinese title/description.
./release.sh --dry-run --language japanese
./release.sh --previews-only            # Reupload the shared gallery in filename order.
```

Use Steam language codes from `supported-languages.json`. `spanish` is Castilian Spanish; `latam` is Latin American Spanish. These are localized titles and descriptions on **one Workshop item**, sharing one mod download. Every listing update explicitly sets its Steam language, including English. It does not upload content, change images, or add change notes.

The publisher verifies the item ID, game, and owning Steam account before mutations. It saves returned text and metadata before changing them, reads back each localized update before recording success, and checks English at the end to detect accidental language overwrites. A listing failure is reported with a nonzero exit code while other languages continue; retry all languages or only the failed language. Previously verified languages are skipped only after checking that the live text still matches. An absent language may return English fallback, so a non-English language is explicitly submitted at least once even if its text equals English.

Full releases also check preview filenames and order, and request each image URL to catch missing images. Missing or out-of-order gallery entries, blank URLs, and failed downloads trigger gallery repair even when the content fingerprint is unchanged. During normal publication and repair, an image is preserved only when its filename and slot match and its downloaded bytes equal the prepared file; changed or unavailable images are uploaded again. Use `./release.sh --previews-only` to force all prepared gallery images to upload again, including unchanged images. This leaves the main thumbnail, mod content, translations, change notes, and content fingerprint untouched. It cannot be combined with `--language`, because every language shares the gallery. After changing the publisher or source images, run `./package.sh` and review `./release.sh --dry-run --previews-only` first. Steam image delivery can lag behind a successful upload; a failed download check is reported as a failure instead of declaring the gallery verified.

Shared content uses a fingerprint stored in Steam item metadata in the same submission as the content. Once Steam reports that fingerprint, a retry skips the content upload and change note, including when a previous submission succeeded but its response was lost locally. Dependencies are reconciled separately so a dependency failure does not repeat the content upload. Listing-only changes do not change the content fingerprint. This marker assumes content is managed through this workflow; an external uploader can change content without updating it. A timeout may leave a Steam operation in flight: let it finish before retrying, and inspect any reported verification failures.

`--dry-run` validates and prints the frozen inputs without connecting to Steam, writing publication receipts, or claiming to know live differences. Live ownership checks, submission, and readback happen only during publication. The publisher has offline regression coverage; a real Steam upload is still needed to confirm end-to-end behavior on the publishing account.

The source-listing validator and planning command remain available independently:

```sh
dotnet run --project tools/WorkshopLocalization -- validate --require-all
dotnet run --project tools/WorkshopLocalization -- dry-run --language schinese
python3 -m unittest discover -s tests -v
```

These source-listing commands run offline and do not prepare or publish a release. Packaging accepts game-path MSBuild overrides as before; release accepts only publication options because it does not build.
