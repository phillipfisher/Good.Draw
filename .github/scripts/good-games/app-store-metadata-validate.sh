#!/usr/bin/env bash
# No Apple credentials here.
set -euo pipefail
python3 -B -m unittest discover -s .github/scripts/good-games -p 'test_*.py'
python3 -B .github/scripts/good-games/app_store.py validate
