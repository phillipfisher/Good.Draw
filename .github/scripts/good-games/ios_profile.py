"""Check the profile and certificate belong to this app, then install the profile."""
import datetime
import hashlib
import os
from pathlib import Path
import plistlib
import re
import shlex
import shutil

import app
from app import require

root = Path(os.environ["SIGNING_DIR"])
p = plistlib.loads((root / "profile.plist").read_bytes())
e = p["Entitlements"]
expiry = p["ExpirationDate"]
require(expiry.replace(tzinfo=datetime.timezone.utc) > datetime.datetime.now(datetime.timezone.utc), "The provisioning profile has expired.")
require(app.TEAM_ID in p["TeamIdentifier"] and e.get("com.apple.developer.team-identifier") == app.TEAM_ID, "The profile is from another Apple team.")
require(e.get("application-identifier") == f"{app.TEAM_ID}.{app.BUNDLE_ID}", f"The profile is not for {app.BUNDLE_ID}.")
require(e.get("get-task-allow") is False and not p.get("ProvisionedDevices") and not p.get("ProvisionsAllDevices"), "Not an App Store distribution profile.")
require(app.APP_GROUP in e.get("com.apple.security.application-groups", []), "The profile lacks the App Group. Enable it on the App ID, then regenerate the profile.")
# SHA-1 is how Apple names identities; it is not used for security here.
allowed = {hashlib.sha1(c, usedforsecurity=False).hexdigest().upper() for c in p["DeveloperCertificates"]}
matches = [(f, n) for f, n in re.findall(r'([0-9A-F]{40}) "([^"]+)"', (root / "identities.txt").read_text()) if f in allowed and n.startswith("Apple Distribution:")]
require(len(set(matches)) == 1, "Expected exactly one Apple Distribution identity that matches the profile.")
uuid = p["UUID"]
require(re.fullmatch(r"[0-9a-fA-F-]{36}", uuid), "Invalid profile UUID.")
(root / "profile-uuid.txt").write_text(uuid)
for folder in ("Library/MobileDevice/Provisioning Profiles", "Library/Developer/Xcode/UserData/Provisioning Profiles"):
    target = Path.home() / folder
    target.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(root / "app.mobileprovision", target / f"{uuid}.mobileprovision")
(root / "identity.env").write_text(f"export SIGNING_IDENTITY={shlex.quote(matches[0][1])}\nexport PROFILE_UUID={uuid}\n")
print(f"The certificate matches the App Store profile, valid until {expiry.date()}.")
