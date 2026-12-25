#!/usr/bin/env bash
# Builds the Release app for a new simulator, draws in it by touch and photographs the real screens. No Apple credentials.
set -euo pipefail
source .github/scripts/good-games/setup.sh
: "${CAPTURE_DEVICE:?}" "${CAPTURE_DIR:?}"
here=.github/scripts/good-games
tools="$RUNNER_TEMP/capture-tools"
mkdir -p "$tools"

install_ios
dotnet build "$APP_PROJECT" -f net11.0-ios -c Release -p:RuntimeIdentifier=iossimulator-arm64
python3 "$here/app.py" src/Good.Draw.App/bin/Release/net11.0-ios/iossimulator-arm64/Good.Draw.App.app

node=node-v24.24.0-darwin-arm64
checked_download "https://nodejs.org/dist/v24.24.0/$node.tar.gz" \
  a729e07b7a04780eaf657544ab0a6d6c25a64a06f835cbc4caf50d9fe4126e14 "$tools/node.tar.gz"
tar -xzf "$tools/node.tar.gz" -C "$tools"
export PATH="$tools/$node/bin:$tools/node_modules/.bin:$PATH" APPIUM_HOME="$tools/appium"
npm install --prefix "$tools" --no-audit --no-fund appium@4.1.0
appium driver install --source=npm appium-xcuitest-driver@13.13.1
python3 -m venv "$tools/venv"
"$tools/venv/bin/pip" install --quiet Pillow==13.0.0

"$tools/venv/bin/python" "$here/capture.py"
