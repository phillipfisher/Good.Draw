#!/usr/bin/env bash
# Builds, signs, verifies and uploads to TestFlight. Never submits for review or releases.
set -euo pipefail
umask 077
source .github/scripts/good-games/setup.sh
here=.github/scripts/good-games
for name in APPLE_CERTIFICATE_BASE64 APPLE_CERTIFICATE_PASSWORD APPLE_PROVISIONING_PROFILE_BASE64 \
            APP_STORE_CONNECT_ISSUER_ID APP_STORE_CONNECT_KEY_ID APP_STORE_CONNECT_PRIVATE_KEY; do
  [[ -n "${!name:-}" ]] || { echo "::error::Missing secret $name"; exit 1; }
done
[[ "$APP_STORE_CONNECT_KEY_ID" =~ ^[A-Za-z0-9]+$ ]] || { echo "::error::Invalid App Store Connect key ID."; exit 1; }
rm -rf artifacts/ios && mkdir -p artifacts/ios "$SIGNING_DIR"

# Settle the cheap questions before the long build: right app, free build number, matching signature.
python3 "$here/ios_version.py" > "$SIGNING_DIR/version.env"
source "$SIGNING_DIR/version.env"
echo "Good Draw $APP_VERSION ($APP_BUILD_NUMBER)"
bash "$here/ios-signing.sh"
source "$SIGNING_DIR/identity.env"
unset APPLE_CERTIFICATE_BASE64 APPLE_CERTIFICATE_PASSWORD APPLE_PROVISIONING_PROFILE_BASE64

# The build and its dependencies get no Apple API secrets.
(
  unset APP_STORE_CONNECT_ISSUER_ID APP_STORE_CONNECT_KEY_ID APP_STORE_CONNECT_PRIVATE_KEY
  install_ios
  dotnet publish "$APP_PROJECT" -f net11.0-ios -c Release \
    -p:RuntimeIdentifier=ios-arm64 -p:ArchiveOnBuild=true -p:BuildIpa=true \
    "-p:ApplicationVersion=$APP_BUILD_NUMBER" \
    "-p:CodesignKey=$SIGNING_IDENTITY" \
    "-p:CodesignProvision=$PROFILE_UUID" \
    "-p:CodesignKeychain=$SIGNING_DIR/signing.keychain-db"
)
python3 "$here/ios_verify_ipa.py"

export API_PRIVATE_KEYS_DIR="$SIGNING_DIR/keys"
mkdir -p "$API_PRIVATE_KEYS_DIR"
printf '%s\n' "$APP_STORE_CONNECT_PRIVATE_KEY" | tr -d '\r' > "$API_PRIVATE_KEYS_DIR/AuthKey_${APP_STORE_CONNECT_KEY_ID}.p8"
unset APP_STORE_CONNECT_PRIVATE_KEY
# No beta-only flag: the same processed build can later be chosen for review.
status=0
xcrun altool --upload-app --type ios --file artifacts/ios/GoodDraw.ipa \
  --apiKey "$APP_STORE_CONNECT_KEY_ID" --apiIssuer "$APP_STORE_CONNECT_ISSUER_ID" \
  --output-format json > "$SIGNING_DIR/receipt.json" || status=$?
python3 "$here/ios_delivery.py" "$status"
