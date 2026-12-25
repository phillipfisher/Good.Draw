#!/usr/bin/env bash
# Imports the owner's certificate into a temporary keychain and checks it against the profile.
set -euo pipefail
umask 077
keychain="$SIGNING_DIR/signing.keychain-db"
password=$(openssl rand -hex 32)
printf '::add-mask::%s\n' "$password"
printf '%s' "$APPLE_CERTIFICATE_BASE64" | base64 -D > "$SIGNING_DIR/distribution.p12"
printf '%s' "$APPLE_PROVISIONING_PROFILE_BASE64" | base64 -D > "$SIGNING_DIR/app.mobileprovision"

security list-keychains -d user | sed -E 's/^ *"(.*)"$/\1/' > "$SIGNING_DIR/keychains.txt"
security create-keychain -p "$password" "$keychain"
security set-keychain-settings -lut 21600 "$keychain"
security unlock-keychain -p "$password" "$keychain"
security list-keychains -d user -s "$keychain"
security import "$SIGNING_DIR/distribution.p12" -k "$keychain" -P "$APPLE_CERTIFICATE_PASSWORD" \
  -T /usr/bin/codesign -T /usr/bin/security -f pkcs12
security set-key-partition-list -S apple-tool:,apple: -s -k "$password" "$keychain" >/dev/null
rm -f "$SIGNING_DIR/distribution.p12"

# Add Apple's intermediate certificate if this runner cannot complete the trust chain.
if ! security find-identity -v -p codesigning "$keychain" | grep -q 'Apple Distribution:'; then
  curl --fail --silent --show-error --location --retry 3 \
    https://www.apple.com/certificateauthority/AppleWWDRCAG3.cer -o "$SIGNING_DIR/wwdr.cer"
  security import "$SIGNING_DIR/wwdr.cer" -k "$keychain" -t cert
fi
security find-identity -v -p codesigning "$keychain" > "$SIGNING_DIR/identities.txt"
security cms -D -i "$SIGNING_DIR/app.mobileprovision" -o "$SIGNING_DIR/profile.plist"
python3 .github/scripts/good-games/ios_profile.py
