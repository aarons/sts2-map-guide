"""Validate translation files and settings keys using only Python's standard library."""

import json
from pathlib import Path
import re
import sys


# Language codes present in the game's localization resources.
SUPPORTED_LANGUAGES = {
    "deu", "eng", "esp", "fra", "ita", "jpn", "kor",
    "pol", "ptb", "rus", "spa", "tha", "tur", "zhs",
}


def unique_keys(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate key: {key}")
        result[key] = value
    return result


def validate():
    root = Path(__file__).resolve().parents[1]
    translations = {}
    for path in sorted((root / "localization").glob("*.json")):
        table = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_keys)
        if not isinstance(table, dict) or not table:
            raise ValueError(f"{path.name}: expected a nonempty object")
        for key, value in table.items():
            if not isinstance(value, str) or not value.strip():
                raise ValueError(f"{path.name}: {key} must contain nonempty text")
        translations[path.stem] = table

    if "eng" not in translations:
        raise ValueError("eng.json is required for fallback text")
    missing_languages = SUPPORTED_LANGUAGES - translations.keys()
    if missing_languages:
        raise ValueError(f"Missing supported languages: {sorted(missing_languages)}")
    expected = set(translations["eng"])
    for language, table in translations.items():
        missing, extra = expected - table.keys(), table.keys() - expected
        if missing or extra:
            raise ValueError(f"{language}: missing {sorted(missing)}, extra {sorted(extra)}")

    menu = (root / "MapGuideCode" / "MapGuideSettingsMenu.cs").read_text(encoding="utf-8")
    used = set(re.findall(r'Localize\("([^"]+)"\)', menu))
    if used != expected:
        raise ValueError(f"Settings keys: missing translations {sorted(used - expected)}, "
                         f"unused translations {sorted(expected - used)}")
    print(f"Validated {len(expected)} settings keys in {len(translations)} languages.")


if __name__ == "__main__":
    try:
        validate()
    except (ValueError, OSError) as error:
        print(f"Localization validation failed: {error}", file=sys.stderr)
        sys.exit(1)
