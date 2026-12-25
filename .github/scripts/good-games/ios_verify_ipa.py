"""Check the built app before it is uploaded."""
import os
from pathlib import Path
import plistlib
import shutil
import subprocess
import zipfile

import app
from app import require

found = list((app.ROOT / "src/Good.Draw.App/bin/Release/net11.0-ios/ios-arm64/publish").glob("*.ipa"))
require(len(found) == 1, f"Expected exactly one IPA, found {len(found)}.")
shutil.copyfile(found[0], app.IPA)
with zipfile.ZipFile(app.IPA) as archive:
    names = archive.namelist()
    plists = [n for n in names if n.startswith("Payload/") and n.endswith(".app/Info.plist") and n.count("/") == 2]
    require(len(plists) == 1, "Could not find the app inside the IPA.")
    info = plistlib.loads(archive.read(plists[0]))
    bundle = plists[0].removesuffix("/Info.plist")
    for key, expected in (("CFBundleIdentifier", app.BUNDLE_ID), ("CFBundleShortVersionString", os.environ["APP_VERSION"]), ("CFBundleVersion", os.environ["APP_BUILD_NUMBER"])):
        require(info.get(key) == expected, f"IPA {key} is {info.get(key)!r}, expected {expected!r}.")
    require("iPhoneOS" in info.get("CFBundleSupportedPlatforms", []), "Not a device build.")
    require(f"{bundle}/PrivacyInfo.xcprivacy" in names, "The privacy manifest is missing.")
    require(plistlib.loads(archive.read(f"{bundle}/PrivacyInfo.xcprivacy")).get("NSPrivacyTracking") is False, "The privacy manifest must declare no tracking.")
    app.verify_content(lambda path: archive.read(f"{bundle}/{path}"))

expanded = Path(os.environ["RUNNER_TEMP"]) / "gooddraw-ipa-check"
shutil.rmtree(expanded, ignore_errors=True)
subprocess.run(["ditto", "-x", "-k", str(app.IPA), str(expanded)], check=True)
signed = expanded / bundle
subprocess.run(["codesign", "--verify", "--deep", "--strict", str(signed)], check=True)
profile = plistlib.loads(subprocess.check_output(["security", "cms", "-D", "-i", str(signed / "embedded.mobileprovision")]))
require(profile["UUID"] == os.environ["PROFILE_UUID"], "The IPA holds an unexpected provisioning profile.")
entitlements = plistlib.loads(subprocess.check_output(["codesign", "-d", "--entitlements", "-", "--xml", str(signed)]))
require(entitlements.get("application-identifier") == f"{app.TEAM_ID}.{app.BUNDLE_ID}", "The app is signed for another identifier.")
require(app.APP_GROUP in entitlements.get("com.apple.security.application-groups", []), "The signed app lacks the App Group, so it could not share players.")
require(not entitlements.get("get-task-allow"), "The app is signed for debugging.")
shutil.rmtree(expanded)
print(f"Verified {info['CFBundleIdentifier']} {info['CFBundleShortVersionString']} ({info['CFBundleVersion']}).")
