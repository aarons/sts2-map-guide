#!/usr/bin/env bash
set -euo pipefail
project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
if [[ "${1:-}" == "--help" || "${1:-}" == "-h" ]]; then
    echo "Usage: ./package.sh [MSBuild arguments]"
    echo "Validate translation freshness and prepare an English Workshop manifest plus all languages."
    echo "Builds a frozen release in workshop/prepared/. Does not install or publish."
    exit 0
fi
exec python3 "$project_dir/scripts/workshop_release.py" package -- "$@"
