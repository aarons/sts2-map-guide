Update only $target for the game's locale '$game_language' (Steam language '$steam_language').
Treat $source as the authoritative source for keys and meaning. The current
English reference is included below. Complete the edits now, leaving them uncommitted.

Map Guide is a Slay the Spire 2 mod showing the maximum encounter counts along
routes ahead of a hovered map node, including that node. Each encounter type is
maximized independently. Legend selections filter encounter types; settings
control whether zero counts are hidden or shown. Text appears in a compact
settings menu, buttons, and tooltips.

Write natural, easy-to-read wording that speakers of this language would expect
in a game. Prefer familiar words and concise sentences. Avoid overly pedantic,
formal, or literal phrasing that makes the text harder to read. Preserve the
meaning and useful distinctions without adding explanations English does not need.

Read the existing translation (create it if missing). Review ALL values, even
when keys have not changed. Preserve correct translations and established game
terminology. Translate additions and changed meanings; remove obsolete keys.
Match English's key order and preserve placeholders, markup, and line breaks.
Write a UTF-8 JSON object with nonempty string values and no duplicate keys.
Follow regional conventions: esp/latam is Latin American Spanish, while
spa/spanish is Castilian Spanish. supported-languages.json defines the mapping.

For context, read README.md (Settings and Map Terminology),
MapGuideCode/MapGuideSettingsMenu.cs (labels and tooltips),
MapGuideCode/MapGuideSettings.cs (saved behavior), and
MapGuideCode/MapGuideLocalization.cs (loading and fallback).
If wording is unclear, inspect relevant code and git history for $source.
Current English remains authoritative over older wording or history.

Do not edit English, other locales, review fingerprints, code, or documentation.
Do not commit, package, publish, or invoke update-localizations.sh. Verify this
file's keys exactly match English. Other locales may still be stale; the caller
validates this file and records its fingerprints after your successful run.
Preserve correct text unchanged when no edit is needed. Summarize changes and
any translation uncertainties in your final response.

English reference ($source):
$english_json

Additional release context:
$context
