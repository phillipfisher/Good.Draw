#!/usr/bin/env bash
# Safe to run twice, and after a failure or cancel. Touches only what ios-signing.sh made.
set -euo pipefail
dir="${RUNNER_TEMP:?}/gooddraw-signing"
if [[ -f "$dir/profile-uuid.txt" ]]; then
  uuid=$(cat "$dir/profile-uuid.txt")
  if [[ "$uuid" =~ ^[0-9A-Fa-f-]{36}$ ]]; then
    rm -f "$HOME/Library/MobileDevice/Provisioning Profiles/$uuid.mobileprovision" \
          "$HOME/Library/Developer/Xcode/UserData/Provisioning Profiles/$uuid.mobileprovision"
  fi
fi
if [[ -s "$dir/keychains.txt" ]]; then
  previous=()
  while IFS= read -r line; do previous+=("$line"); done < "$dir/keychains.txt"
  security list-keychains -d user -s "${previous[@]}" || true
fi
if [[ -f "$dir/signing.keychain-db" ]]; then
  security delete-keychain "$dir/signing.keychain-db" || true
fi
rm -rf "$dir" "$RUNNER_TEMP/gooddraw-ipa-check"
