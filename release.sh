#!/usr/bin/env bash

set -euo pipefail

project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
workspace_dir="$project_dir/workshop"
uploader_dir="$project_dir/references/ModUploader-osx-arm64"

if [[ "${1:-}" == "--help" || "${1:-}" == "-h" ]]; then
    echo "Usage: ./release.sh [MSBuild arguments]"
    echo "Build a Release package and upload it to Steam Workshop."
    echo "Validates local Workshop translations first; localized uploads are not enabled yet."
    echo "Uses workshop/workshop.json visibility and workshop/mod_id.txt when present."
    echo "Steam must be running and signed in to the publishing account."
    exit 0
fi

if [[ ! -x "$uploader_dir/ModUploader" ]]; then
    echo "Error: executable not found at $uploader_dir/ModUploader" >&2
    echo "Extract the macOS ARM64 uploader and place its entire folder there." >&2
    exit 1
fi

if [[ ! -f "$workspace_dir/image.png" ]]; then
    echo "Error: add workshop/image.png (PNG, less than 1 MB) before releasing." >&2
    exit 1
fi

if ! command -v dotnet >/dev/null 2>&1; then
    echo "Error: the .NET 9 SDK is required, but 'dotnet' was not found." >&2
    exit 1
fi

# Offline preflight only until the Steam localization update path is implemented.
dotnet run --project "$project_dir/tools/WorkshopLocalization/WorkshopLocalization.csproj" \
    --configuration Release -- validate --workspace "$workspace_dir"

"$project_dir/package.sh" "$@"

# The uploader treats every file in previews/ as an image, including Finder metadata.
rm -f -- "$workspace_dir/previews/.DS_Store"

# Run beside steam_appid.txt and the Steam library shipped with the uploader.
cd -- "$uploader_dir"
echo "Uploading to Steam Workshop using $workspace_dir/workshop.json..."
./ModUploader upload -w "$workspace_dir"
