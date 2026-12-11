# Slay the Spire 2 modding reference

Map Guide is a small, code-only UI mod. These notes describe the approaches used in this checkout as a starting point for future mods, not a framework or a promise of compatibility. The game and modding ecosystem are in beta; revisit game APIs, scene names, resource paths, and publishing assumptions against the build you are targeting. See [README.md](../README.md) for detailed setup and release operations.

**Architecture at a glance**

| File | Responsibility |
| --- | --- |
| [MainFile.cs](../MapGuideCode/MainFile.cs) | `[ModInitializer]` entry point: load settings and attach to the active Godot `SceneTree`. |
| [MapPointEncounterPreview.cs](../MapGuideCode/MapPointEncounterPreview.cs) | Discover relevant nodes, calculate encounter counts from the map model, and construct/position previews. |
| [MapEncounterFilter.cs](../MapGuideCode/MapEncounterFilter.cs) | Stable encounter-type bits for saved filters, independent of game enum values and other mods. |
| [MapGuideSettings.cs](../MapGuideCode/MapGuideSettings.cs) | Reads and writes Godot `ConfigFile` text. Stable uses `user://map_guide.cfg`. The beta imports that file when its account has no stored settings and saves subsequent edits through `ModStorage.For("MapGuide")`. |
| [MapGuideSettingsMenu.cs](../MapGuideCode/MapGuideSettingsMenu.cs) | Settings controls, focus behavior, localized labels, and fonts. |
| [MapGuideLocalization.cs](../MapGuideCode/MapGuideLocalization.cs) | Embedded translation loading and fallback lookup. |

The [project](../MapGuide.csproj) targets .NET 9 and references the installed game's `sts2.dll` and `GodotSharp.dll` without copying them into the mod. Distribution is a DLL plus [mod metadata](../MapGuide.json); there is no Harmony, BaseLib, or `.pck` dependency here. That fits this informational UI feature; other mods may benefit from patches, shared libraries, or packaged assets.

**Patterns worth carrying forward**

- Observe both existing scene nodes and `SceneTree.NodeAdded`. Wait for `Ready` before using a node's initialized state, prevent duplicate attachment with instance IDs, and remove subscriptions/tracking on `TreeExiting`, including exit before readiness. Parent injected controls to the screen or node that owns their lifetime.
- Calculate from the game model rather than neighboring UI nodes, whose readiness may differ. Here, recursive traversal of `MapPoint.Children` memoizes counts during each preview's calculation. Each encounter type is maximized independently, including the starting node; the totals need not describe one route. Counts assume the map stays fixed after attachment—dynamic map edits would need invalidation.
- Reuse game resources and public control signals where they fit. `Focused`/`Unfocused` support mouse and controller previews; decorative controls use `MouseFilter.Ignore` so map clicks pass through. Visible previews reposition in map-local coordinates as scrolling or viewport size changes. Set `TextureRect.ExpandMode` before sizing to avoid an asset's intrinsic minimum size.
- Match state lifetime to its purpose: the active settings tab belongs to a map screen, while encounter filters and display preferences survive restarts. Previews compare the saved filter mask to skip unchanged layout work. The settings popup handles cancel, navigation focus, and hiding with its owner.

Scene paths such as `MapLegend` and `res://` assets are concrete dependencies, even without method patches. After a game update, inspect these integration points and test screen reopening, scrolling/resizing, mouse/controller input, and settings persistence. Compilation alone does not verify UI behavior.

**In-game localization**

[localization/eng.json](../localization/eng.json) owns the keys and English wording. Other `localization/<game-code>.json` files contain matching string keys. MSBuild embeds them as `MapGuide.Localization.<code>.json`; edits require a rebuild and game restart.

This is a mod-owned lookup table. The settings menu reads `LocManager.Instance.Language`, subscribes to locale changes, and unsubscribes when its screen exits. Missing or blank translated values and unsupported languages fall back to English; an unknown English key displays the key itself. Text fonts use `FontManager.GetSubstituteFont(language, FontType.Bold)` with the game's Kreon font as fallback. Check translated labels and tooltips in-game for glyph coverage and fit.

The [validator](../scripts/validate_localization.py) checks nonempty strings, duplicate keys, locale coverage, and exact key agreement. Its English usage check currently scans literal `Localize("...")` calls in the settings menu; extend that check if text moves into other features.

**Workshop localization**

[workshop/localizations/english.json](../workshop/localizations/english.json) independently owns listing copy. Each Steam-language JSON contains exactly `title` and `description`, preserving Steam markup and links. The current validators cap these at 128 and 7,999 UTF-8 bytes respectively, not characters. Shared publishing options and change notes live in [workshop/settings.json](../workshop/settings.json); change notes are not automatically translated. `workshop/generated/workshop.json` is generated, not an English source.

[supported-languages.json](../supported-languages.json) maps the 14 game codes to Steam codes. In particular, `esp → latam` is Latin American Spanish and `spa → spanish` is Castilian Spanish. Adding languages also requires adapting the fixed counts in the Python and C# validators.

All listing languages belong to one Workshop item and share its download and images. The [Steam client](../tools/WorkshopLocalization/SteamWorkshopClient.cs) explicitly calls `SetItemUpdateLanguage` for every listing, including English. The publisher reads text back to verify updates; Steam can return English fallback for an absent translation, so matching text alone does not prove that language was submitted.

**Translation and release loop**

```sh
./install.sh                 # Validate English, build, install; restart and test.
./update-localizations.sh    # Review stale translations in both groups.
./update-localizations.sh --check  # Validate freshness without edits/model calls.
./package.sh                 # Validate translations and freeze release inputs.
./release.sh --dry-run       # Inspect frozen inputs offline.
./release.sh                 # Publish with Steam running on the owning account.
```

The updater uses an authenticated Codex CLI session per stale non-English file, with separate [game](../scripts/prompts/game-localization.md) and [Workshop](../scripts/prompts/workshop-localization.md) prompts. They favor natural wording and preserve meaning/formatting; the Workshop prompt also requires a translated AI-translation disclosure at the end of non-English descriptions.

[localization-review.json](../localization-review.json) stores hashes of parsed English and translated content after validated review. The two groups become stale independently; formatting-only changes do not invalidate them. Review the translation diff and commit the record alongside it. Hashes track reviewed content, not linguistic quality or publication. Prompt changes are not fingerprinted: use `--force` to apply revised guidance to already-current files; `--context "..."` supplies wording context.

Packaging freezes the mod, listings, assets, and publisher. Release uses that snapshot, rejects changed inputs, and never rebuilds or translates. `--language japanese` retries only that listing. The current publisher updates an existing item and uses macOS/native Steam dependencies; consult the README before reusing it on another platform.

**Starting another mod**

Replace the mod/assembly identity, metadata, resource prefix, settings filename, install/uninstall paths, and feature-specific translation prompts/validation. Review `affects_gameplay` and compatibility metadata for the new behavior. Provision a separate Workshop item before publishing: never carry over Map Guide's `workshop/mod_id.txt`, prepared output, publication receipts, or translation review records as the new mod's state. Keep the useful lifecycle and localization patterns, and choose dependencies and UI hooks to suit the new feature.

### Map accessibility and maximum comparisons

`MapTravel.GetTravelablePointsFrom(IRunState, MapPoint)` is the game's generic
next-destination API. In the installed game, it checks
`Hook.ShouldAllowFreeTravel(runState)`: true returns every point in the next row;
false returns the current point's children. `WingedBoots.ShouldAllowFreeTravel`
returns true until its three uses are exhausted. Custom models can participate
through the same hook; no relic ID checks are needed.

Map Guide reads `NMapPoint.State == MapPointState.Travelable`, the results already
computed by `NMapScreen.RecalculateTravelability`. This also preserves the screen's
special handling for the start and bosses without calling hooks repeatedly or
accessing private run state. It is independent of temporary input disabling.
`MapAccessibility` caches the descendants of those destinations and invalidates
when the destination set changes. Screen and node registrations are removed on
exit. Only focused previews poll the states.

The accessible comparison includes those destinations and their ordinary connected
descendants. It excludes visited nodes and abandoned branches from gold highlights.
It does not simulate movement charges or call the travel API at hypothetical future
positions: a live-state hook would otherwise grant the same limited-use ability at
every simulated step. Custom movement that bypasses the game's travelable states
cannot be inferred by this approach.

Run graph checks with `dotnet run --project tests/MapRouteAnalysisTests`.
In-game checks: compare both settings on a split with different maxima, advance
past the split, reopen settings, and repeat with usable/exhausted Winged Boots.
Check ties, filtering, zeroes, a new act, controller scrolling, and small viewports.
