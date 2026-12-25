# Sourced by the adapters. Installs the SDK from global.json into this job's temporary folder.
export DOTNET_NOLOGO=true DOTNET_CLI_TELEMETRY_OPTOUT=true
: "${RUNNER_TEMP:?These scripts run on a GitHub runner.}"
export SIGNING_DIR="$RUNNER_TEMP/gooddraw-signing"
export APP_PROJECT=src/Good.Draw.App/Good.Draw.App.csproj

checked_download() { # url sha256 target
  curl --fail --silent --show-error --location --retry 3 "$1" -o "$3"
  echo "$2  $3" | shasum -a 256 -c - >/dev/null || { echo "::error::Checksum mismatch: $1"; exit 1; }
}

install_dotnet() {
  # Microsoft's installer at a fixed commit.
  checked_download \
    https://raw.githubusercontent.com/dotnet/install-scripts/ee83f9c42135205be4e0503bd472b6f99c9b7d51/src/dotnet-install.sh \
    082f7685e156738a1b2e2ed8381a621870d4ce8e8c59278034556f05c186eb2e "$RUNNER_TEMP/dotnet-install.sh"
  export DOTNET_ROOT="$RUNNER_TEMP/dotnet" DOTNET_MULTILEVEL_LOOKUP=0
  export PATH="$DOTNET_ROOT:$PATH"
  bash "$RUNNER_TEMP/dotnet-install.sh" --jsonfile global.json --install-dir "$DOTNET_ROOT" --no-path
  dotnet --version
}

install_ios() {
  install_dotnet
  dotnet workload install maui-ios maui-android # restore covers every target framework of the project
  local ios xcode
  ios=$(ls -d "$DOTNET_ROOT"/packs/Microsoft.iOS.Sdk.net11.0_* | sed 's/.*_//' | sort -V | tail -n 1)
  xcode="/Applications/Xcode_${ios}.app"
  if [[ ! -d "$xcode" ]]; then
    echo "::error::iOS workload $ios needs $xcode, which this runner does not have."
    ls -d /Applications/Xcode*.app || true
    exit 1
  fi
  sudo xcode-select -s "$xcode/Contents/Developer"
  xcodebuild -version
}
