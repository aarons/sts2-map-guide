#!/usr/bin/env bash

set -euo pipefail

project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
workspace_dir="$project_dir/workshop"

# Keep Finder metadata out of the Workshop preview images.
rm -f -- "$workspace_dir/previews/.DS_Store"

if ! command -v python3 >/dev/null 2>&1; then
    echo "Error: Python 3 is required to create versioned ZIP archives." >&2
    exit 1
fi

python3 "$project_dir/scripts/validate_localization.py"

if ! command -v dotnet >/dev/null 2>&1; then
    echo "Error: the .NET 9 SDK is required, but 'dotnet' was not found." >&2
    echo "Install it from https://dotnet.microsoft.com/download/dotnet/9.0" >&2
    exit 1
fi

dotnet_version="$(dotnet --version)"
dotnet_major="${dotnet_version%%.*}"
if [[ ! "$dotnet_major" =~ ^[0-9]+$ ]] || (( dotnet_major < 9 )); then
    echo "Error: the .NET 9 SDK is required; found version $dotnet_version." >&2
    exit 1
fi

build_dir="$(mktemp -d "${TMPDIR:-/tmp}/map-guide-package.XXXXXX")"
trap 'rm -rf -- "$build_dir"' EXIT

echo "Building Map Guide for Steam Workshop..."
dotnet build "$project_dir/MapGuide.csproj" "$@" \
    --configuration Release --output "$build_dir" -p:InstallMod=false

# Stage only the runtime files. Keep the previous package if building fails.
mkdir "$build_dir/content"
cp "$build_dir/MapGuide.dll" "$project_dir/MapGuide.json" "$build_dir/content/"

# Archive both the previous package and the new build before replacing content.
python3 - "$project_dir/archive" "$workspace_dir/content" "$build_dir/content" <<'PY'
import json
import re
import sys
from pathlib import Path
from zipfile import ZipFile, BadZipFile, ZIP_DEFLATED

archive_dir = Path(sys.argv[1])
archive_dir.mkdir(exist_ok=True)
for content_dir in map(Path, sys.argv[2:]):
    if not content_dir.exists():
        continue
    version = json.loads((content_dir / "MapGuide.json").read_text())["version"]
    if not isinstance(version, str) or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._+-]*", version):
        raise SystemExit(f"Invalid archive version in {content_dir / 'MapGuide.json'}")
    files = {name: (content_dir / name).read_bytes()
             for name in ("MapGuide.dll", "MapGuide.json")}
    number = 1
    while True:
        suffix = "" if number == 1 else f"-{number}"
        destination = archive_dir / f"MapGuide-{version}{suffix}.zip"
        try:
            archive = ZipFile(destination, "x", compression=ZIP_DEFLATED)
        except FileExistsError:
            # Reuse identical packages; never overwrite a different build.
            try:
                with ZipFile(destination) as existing:
                    if set(existing.namelist()) == set(files) and all(
                        existing.read(name) == data for name, data in files.items()
                    ):
                        break
            except BadZipFile:
                pass
            number += 1
            continue
        try:
            with archive:
                for name, data in files.items():
                    archive.writestr(name, data)
        except BaseException:
            destination.unlink()
            raise
        print(f"Archived package: {destination}")
        break
PY

rm -rf -- "$workspace_dir/content"
mv "$build_dir/content" "$workspace_dir/content"

echo "Package ready: $workspace_dir/content"
echo "Edit $workspace_dir/workshop.json before uploading."
if [[ ! -f "$workspace_dir/image.png" ]]; then
    echo "Before uploading, add $workspace_dir/image.png (less than 1 MB)."
fi
echo "Packaging does not upload to Steam."
