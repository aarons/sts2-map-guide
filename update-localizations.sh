#!/usr/bin/env bash

set -euo pipefail

project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
context="No additional release context supplied."
codex_args=(exec --cd "$project_dir" --sandbox workspace-write)

usage() {
    cat <<'EOF'
Usage: ./update-localizations.sh [--context TEXT] [--model MODEL]
Update every non-English localization in a separate Codex run, then validate.
Requires Python 3 and an installed, authenticated Codex CLI.
Uses your configured Codex model unless --model is supplied.
Edits are left in the working tree for review; failures stop the script.
EOF
}

while (( $# )); do
    case "$1" in
        --help|-h) usage; exit 0 ;;
        --context|--model)
            if (( $# < 2 )) || [[ -z "$2" || "$2" == --* ]]; then
                echo "Error: $1 requires a value." >&2
                exit 1
            fi
            if [[ "$1" == --context ]]; then
                context="$2"
            else
                codex_args+=(--model "$2")
            fi
            shift 2
            ;;
        *) echo "Error: unknown argument: $1" >&2; usage >&2; exit 1 ;;
    esac
done

for dependency in python3 codex; do
    if ! command -v "$dependency" >/dev/null 2>&1; then
        echo "Error: $dependency is required." >&2
        exit 1
    fi
done

# Check English before spending any model calls. Other files may be out of date.
python3 - "$project_dir" <<'PY'
from pathlib import Path
import sys
sys.path.insert(0, str(Path(sys.argv[1]) / "scripts"))
import json
from validate_localization import unique_keys, supported_languages

supported = supported_languages()
extra = {p.stem for p in (Path(sys.argv[1]) / "localization").glob("*.json")} - supported.keys()
if extra:
    raise SystemExit(f"Error: unsupported game locales: {sorted(extra)}")

path = Path(sys.argv[1]) / "localization/eng.json"
table = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_keys)
if not isinstance(table, dict) or not table or any(
    not isinstance(value, str) or not value.strip() for value in table.values()
):
    raise SystemExit("Error: eng.json must be a nonempty object of nonempty strings.")
PY

languages="$(python3 - "$project_dir" <<'PY'
from pathlib import Path
import sys
sys.path.insert(0, str(Path(sys.argv[1]) / "scripts"))
from validate_localization import supported_languages
print("\n".join(sorted(supported_languages())))
PY
)"
while IFS= read -r language; do
    [[ "$language" == eng ]] && continue
    echo "Updating localization/$language.json..."
    if ! codex "${codex_args[@]}" - <<EOF
Update only localization/$language.json for the game's locale '$language'.
Treat the current localization/eng.json as the authoritative source for both
keys and meaning. Complete the edits now, leaving them uncommitted for review.

Map Guide is a Slay the Spire 2 mod showing the maximum encounter counts along
routes ahead of a hovered map node, including that node. Each encounter type is
maximized independently. Legend selections filter encounter types; settings
control whether zero counts are hidden or shown. Text appears in a compact
settings menu, buttons, and tooltips, so use concise, natural game UI wording.

Read English and this locale's existing translations (create the file if missing). Review ALL values, even
when the keys have not changed. Preserve correct translations and established
terminology. Translate additions and changed meanings; remove obsolete keys.
Match English's key order, preserve placeholders, markup and escape sequences,
and write a UTF-8 JSON object with nonempty string values and no duplicate keys.
Use the existing locale's regional conventions, including for Spanish variants.
supported-languages.json maps game codes to Steam language names: esp is Latin
American Spanish (latam), and spa is Castilian Spanish (spanish).

For context, read README.md (Settings and Map Terminology),
MapGuideCode/MapGuideSettingsMenu.cs (labels and tooltips),
MapGuideCode/MapGuideSettings.cs (saved behavior), and
MapGuideCode/MapGuideLocalization.cs (loading and fallback).
If wording is unclear, inspect relevant code in MapGuideCode/ and use git diff
and git log -- localization/eng.json to understand recent changes. Current
English remains authoritative over older wording or history.

Do not edit English, other locales, code, documentation, or validation scripts.
Do not commit, package, publish, or invoke this update script. Verify this file's
keys exactly match English. The caller will validate all locales after the loop;
other locales may still be stale during your run. Summarize changes and any
translation uncertainties in your final response.

Additional release context:
$context
EOF
    then
        echo "Error: Codex failed for $language; review partial edits before rerunning." >&2
        exit 1
    fi
done <<< "$languages"

python3 "$project_dir/scripts/validate_localization.py"
echo "Localizations updated and validated. Review git diff -- localization/ before packaging."
