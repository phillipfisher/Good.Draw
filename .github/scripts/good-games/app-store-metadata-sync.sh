#!/usr/bin/env bash
# Preview unless APPLY_CHANGES is true. Never submits for review or releases.
set -euo pipefail
mode=preview
[[ "${APPLY_CHANGES:-false}" == true ]] && mode=apply
python3 -B .github/scripts/good-games/app_store.py "$mode"
