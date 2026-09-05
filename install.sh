#!/usr/bin/env bash

set -euo pipefail

project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
project_file="$project_dir/Pathfinder.csproj"

if ! command -v dotnet >/dev/null 2>&1; then
    echo "Error: the .NET 9 SDK is required, but 'dotnet' was not found." >&2
    echo "Install it from https://dotnet.microsoft.com/download/dotnet/9.0" >&2
    exit 1
fi

dotnet_version="$(dotnet --version)"
dotnet_major="${dotnet_version%%.*}"
if [[ ! "$dotnet_major" =~ ^[0-9]+$ ]] || (( dotnet_major < 9 )); then
    echo "Error: the .NET 9 SDK is required; found version $dotnet_version." >&2
    echo "Install it from https://dotnet.microsoft.com/download/dotnet/9.0" >&2
    exit 1
fi

echo "Building and installing Pathfinder..."
dotnet build "$project_file" --configuration Release "$@"
echo "Pathfinder installed successfully. Restart Slay the Spire 2 to load it."
