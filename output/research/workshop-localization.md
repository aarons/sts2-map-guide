**Implementation follow-up**

The four-command workflow is now implemented. `install.sh` validates English without
changing translations or Workshop sources. `package.sh` requires current translation
reviews, generates the English manifest from `workshop/settings.json` and the English
listing, and freezes all languages, content, images, and the built publisher under
`workshop/prepared/`. `release.sh` validates that snapshot and launches the prepared
C# publisher without rebuilding or translating. It supports per-language retries,
Steam-side content fingerprints, ownership checks, backups, and listing readback.
Offline regression checks cover the release boundaries and failure recovery; live
Steam publication has not been exercised during implementation. The historical
research and first-pass status below describe the earlier state.

---

**Status**

Follow-up: `update-localizations.sh` now reviews both in-game and Workshop text
using independent English/translation content fingerprints in
`localization-review.json`. Separate prompts emphasize natural, readable language.
`--force` reviews all translations; `--check` reports validation and freshness
without model calls or edits. Initial fingerprints for all 26 non-English files
were populated after maintainer confirmation that the translations were current,
without model calls. Subsequent records are saved after each successful validated
review. Packaging and release integration remain pending.

• Implemented the first pass:

  - Separate English and Chinese Workshop translation files.
  - Shared catalog limiting support to the 14 in-game languages.
  - Independent C# validation/dry-run command, called by release.sh before packaging.
  - Documentation of the remaining work.

Both builds and all 8 tests pass.

---

**Steam Workshop listing localization research — September 9, 2026**

Automatic localized title and description updates are supported by Steam. For Map Guide, the recommended approach is a separate C# command using Steamworks.NET, alongside the existing content uploader. This research establishes API and local-library support; it does not establish a successful live upload.

The scope is Slay the Spire 2, based on this repository and its installed Mega Crit uploader.

**Evidence**

Valve provides `SetItemUpdateLanguage` specifically to select the language of an item's title and description update. Omitting it selects English. A language-specific update follows this sequence (pseudocode):

```text
handle = StartItemUpdate(appId, existingItemId)
SetItemUpdateLanguage(handle, language)
SetItemTitle(handle, translatedTitle)
SetItemDescription(handle, translatedDescription)
SubmitItemUpdate(handle, null)
```

Use a fresh update per language, check setter results, and await each submission's completion result. The companion query API supports language selection through `SetLanguage`; request long descriptions for verification. Language selection here applies to title and description, so it should not be treated as a localization mechanism for change notes or screenshots. [Valve ISteamUGC reference](https://partner.steamgames.com/doc/api/isteamugc?language=english#SetItemUpdateLanguage).

Mega Crit's source was inspected at commit `d7b7e6b16c413d5a124f474f9e5104ef01f76ab1`. Its configuration has no language field, its CLI has no language option, and its upload path never calls `SetItemUpdateLanguage`. It also submits content and preview updates on each upload. Consequently, repeatedly feeding translated manifests to the stock uploader would replace the English text rather than populate separate translations. [Configuration source](https://github.com/megacrit/sts2-mod-uploader/blob/d7b7e6b16c413d5a124f474f9e5104ef01f76ab1/src/ModConfig.cs), [CLI source](https://github.com/megacrit/sts2-mod-uploader/blob/d7b7e6b16c413d5a124f474f9e5104ef01f76ab1/src/Program.cs), [upload source](https://github.com/megacrit/sts2-mod-uploader/blob/d7b7e6b16c413d5a124f474f9e5104ef01f76ab1/src/UploadCommand.cs).

Local inspection confirmed:

- `release.sh` invokes the installed macOS ARM64 Mega Crit uploader.
- `workshop/mod_id.txt` identifies existing item `3796995909`; the uploader's app ID is `2868840`.
- The installed `libsteam_api.dylib` contains ARM64 and x86_64 code. Symbol inspection found `SteamAPI_ISteamUGC_SetItemUpdateLanguage` and the title, description, start, and submit functions.
- `update-localizations.sh` maintains in-game settings translations. It does not maintain Workshop listing translations.

**Options assessed**

| Approach | Assessment |
| --- | --- |
| Separate Steamworks.NET command | Recommended. Fits the repository's C# tooling and can focus on listing text. Keep native and managed library versions compatible. |
| Extend Mega Crit's uploader | Feasible alternative: add localization data and a separate text-update path. A language field alone would still run the full upload workflow. |
| Python calling the native library | Technically plausible given the exported functions. Requires explicit native signatures, callback handling, and ABI care; C# offers a more natural fit here. |
| SteamCMD | Valve documents `workshop_build_item` and its VDF fields, but does not document a language field in that schema. Localization support through this command remains unverified. [Valve implementation guide](https://partner.steamgames.com/doc/features/workshop/implementation#SteamCmdIntegration). |
| HTTP Web API | The documented `IPublishedFileService` interface does not expose a localized title/description update method. Several other mutations require publisher credentials. An ordinary user API key is not an established solution. [Valve Web API reference](https://partner.steamgames.com/doc/webapi/IPublishedFileService). |
| Existing third-party uploader | `gibbo101/steam-workshop-uploader` exposes a language setting, but documents Linux x64 as its tested platform and a full upload sequence. Useful reference, not a verified Mac replacement. [Project README](https://github.com/gibbo101/steam-workshop-uploader#readme). |
| Browser automation | Plausible fallback using the language selector the user observed. A script would load each locale, fill its fields, save, and verify persistence. Selectors, save behavior, and authentication would need inspection; this research did not test the editor. |

The native client API requires Steam to be running under the same OS user, an identifiable app ID, and an active account with a license for the game. Plan to run from the Mac's publishing account, as with the existing uploader. This is a local automation design; unattended cloud CI would require a separate authentication/runtime investigation. [Valve initialization documentation](https://partner.steamgames.com/doc/api/steam_api#SteamAPI_Init).

**Proposed implementation**

Store listing translations in `workshop/localizations/<steam-language>.json`, each containing `title` and `description`. Keep these separate from in-game UI text. Use Steam API codes such as `english`, `schinese`, `japanese`, `koreana`, and `brazilian`. Spanish has separate `spanish` and `latam` codes; confirm which game locale corresponds to each before mapping the repository's `esp` and `spa` files. [Steam language codes](https://partner.steamgames.com/doc/store/localization/languages).

The command should:

1. Validate all translation files before connecting; provide a dry run showing the item ID, languages, and proposed text changes.
2. Read the existing item ID, check the target app and publishing account, and save the current localized text before applying changes.
3. Process languages sequentially, setting only title and description. Record success per language so a partial failure can be resumed without repeating completed work.
4. Read back each translation and compare it with the input. Test at least two distinct languages and recheck English to establish that separate entries persist.
5. Report failures with a nonzero exit status. Integrate with `release.sh` only after the independent command works.

When introducing an English translation file, choose one authoritative English source: the current `workshop.json` contains bilingual text and the normal release command will continue submitting that text. Avoid having two commands alternately overwrite English with different versions.

A first implementation should prove reading and dry-run behavior, then validate an explicitly selected translation upload. Translation generation can be added as a separate preparation step. No live Workshop updates, uploader replacements, or release-script changes were made during this research.
