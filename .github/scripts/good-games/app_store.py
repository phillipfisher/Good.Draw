#!/usr/bin/env python3
"""Compare or update the App Store listing from appstore/listing.json.

Only the fields named below can be written. This never attaches a build, submits for review, releases, or changes
price, age rating or privacy answers.
"""
import base64
import contextlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.parse import quote, urlencode, urlsplit
from urllib.request import HTTPRedirectHandler, Request, build_opener

import app

ORIGIN = "https://api.appstoreconnect.apple.com"
LISTING = app.ROOT / "appstore/listing.json"
EDITABLE = {"PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "METADATA_REJECTED", "REJECTED", "INVALID_BINARY"}
BUSY = {"WAITING_FOR_REVIEW", "IN_REVIEW", "PENDING_DEVELOPER_RELEASE", "PENDING_APPLE_RELEASE", "PROCESSING_FOR_APP_STORE", "WAITING_FOR_EXPORT_COMPLIANCE"}
VERSION_FIELDS = {"description": 4000, "promotionalText": 170, "keywords": 100, "supportUrl": 2048, "marketingUrl": 2048, "whatsNew": 4000}
APP_FIELDS = {"privacyPolicyUrl": 2048, "name": 30, "subtitle": 30}
WEBSITE = "/Good.Games.Website/"


def check(ok, reason):
    if not ok:
        raise ValueError(reason)


# ---- the listing file ----

def validate(data):
    check(isinstance(data, dict) and set(data) == {"appId", "bundleId", "platform", "version", "locale", "copyright", "versionMetadata", "appMetadata"}, "Unexpected or missing listing keys")
    check(data["bundleId"] == app.BUNDLE_ID and data["platform"] == "IOS", "Wrong app or platform")
    check(isinstance(data["appId"], str) and re.fullmatch(r"\d{6,12}", data["appId"]), "appId must be the numeric Apple ID")
    check(isinstance(data["version"], str) and re.fullmatch(r"\d+(\.\d+){1,2}", data["version"]), "Expected an exact version such as 1.0.0")
    check(data["locale"] == "en-US", "Only English (US) is managed")
    check(isinstance(data["copyright"], str) and 1 <= len(data["copyright"]) <= 200, "Invalid copyright")
    for group, allowed in (("versionMetadata", VERSION_FIELDS), ("appMetadata", APP_FIELDS)):
        fields = data[group]
        check(isinstance(fields, dict) and fields and not set(fields) - set(allowed), f"Unexpected or missing fields in {group}")
        for name, value in fields.items():
            check(isinstance(value, str) and value.strip() and len(value) <= allowed[name], f"{name} must be text of at most {allowed[name]} characters")
            if name.endswith("Url"):
                url = urlsplit(value)
                check(url.scheme == "https" and url.hostname == "phillipfisher.github.io" and url.path.startswith(WEBSITE) and not re.search(r"\s", value), f"{name} must be a Good Games website page")
    check({"description", "promotionalText", "keywords", "supportUrl", "marketingUrl"} <= set(data["versionMetadata"]), "Missing version field")
    check({"privacyPolicyUrl", "name", "subtitle"} <= set(data["appMetadata"]), "Missing app field")
    keywords = data["versionMetadata"]["keywords"]
    check(all(w and w == w.strip() for w in keywords.split(",")) and len(keywords.encode()) <= 100, "Keywords must be comma-separated without spaces, at most 100 bytes")
    return data


def load():
    return validate(json.loads(LISTING.read_text(encoding="utf-8")))


# ---- Apple's API ----

def b64(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def der_to_raw(der):
    """OpenSSL writes an ECDSA signature as two DER integers; a token needs them as 64 fixed bytes."""
    check(len(der) >= 8 and der[0] == 0x30 and der[1] == len(der) - 2, "Unexpected signature")
    position, parts = 2, []
    for _ in range(2):
        check(position + 2 <= len(der) and der[position] == 2, "Malformed signature")
        size = der[position + 1]
        chunk = der[position + 2:position + 2 + size]
        check(1 <= size <= 33 and len(chunk) == size and not chunk[0] & 0x80, "Malformed signature")
        parts.append(int.from_bytes(chunk, "big").to_bytes(32, "big"))
        position += 2 + size
    check(position == len(der), "Malformed signature")
    return b"".join(parts)


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *_):
        return None


class Apple:
    def __init__(self, issuer, key_id, key_path):
        self.issuer, self.key_id, self.key_path = issuer, key_id, key_path
        self.opener = build_opener(NoRedirect())

    def token(self):
        now = int(time.time())
        parts = ({"alg": "ES256", "kid": self.key_id, "typ": "JWT"}, {"iss": self.issuer, "iat": now, "exp": now + 600, "aud": "appstoreconnect-v1"})
        text = ".".join(b64(json.dumps(p, separators=(",", ":")).encode()) for p in parts)
        signed = subprocess.run(["openssl", "dgst", "-sha256", "-sign", str(self.key_path)], input=text.encode(), capture_output=True, check=False)
        check(signed.returncode == 0, "Could not sign with the configured Apple key")
        return text + "." + b64(der_to_raw(signed.stdout))

    def request(self, method, path, payload=None):
        url = path if path.startswith(ORIGIN + "/") else ORIGIN + path
        parts = urlsplit(url)
        check(parts.scheme == "https" and parts.netloc == urlsplit(ORIGIN).netloc and (parts.path.startswith("/v1/") or method == "GET" and parts.path.startswith("/v2/appAvailabilities/")), "Unexpected Apple API URL")
        request = Request(url, method=method, data=json.dumps(payload).encode() if payload else None,
                          headers={"Authorization": "Bearer " + self.token(), "Accept": "application/json", "Content-Type": "application/json"})
        try:
            with self.opener.open(request, timeout=45) as response:
                return {} if response.status == 204 else json.load(response)
        except HTTPError as error:
            # Only Apple's error codes: never headers, tokens or whole responses.
            try:
                codes = ", ".join(str(e.get("code", ""))[:100] for e in json.load(error).get("errors", []))
            except (ValueError, AttributeError):
                codes = ""
            raise RuntimeError(f"Apple {method} {parts.path}: HTTP {error.code} {codes}") from None
        except URLError:
            raise RuntimeError(f"Apple {method} {parts.path}: network request failed") from None

    def list(self, path, **params):
        path += "?" + urlencode({"limit": 100, **params})
        result, seen = [], set()
        while path:
            check(path not in seen and len(seen) < 30, "Unexpected API pagination")
            seen.add(path)
            body = self.request("GET", path)
            result.extend(body["data"])
            path = body.get("links", {}).get("next")
        return result


@contextlib.contextmanager
def connect():
    issuer, key_id, private = (os.environ.get("APP_STORE_CONNECT_" + n, "") for n in ("ISSUER_ID", "KEY_ID", "PRIVATE_KEY"))
    check(issuer and key_id and private, "Missing App Store Connect secrets")
    check(re.fullmatch(r"[A-Za-z0-9]+", key_id) and re.fullmatch(r"[0-9a-fA-F-]{36}", issuer), "Invalid App Store Connect identifiers")
    with tempfile.TemporaryDirectory() as folder:
        key = Path(folder) / "key.p8"
        key.touch(0o600)
        key.write_text(private.replace("\r", "").strip() + "\n", encoding="utf-8")
        yield Apple(issuer, key_id, key)


def one(items, label):
    check(len(items) == 1, f"Expected one {label}, found {len(items)}")
    return items[0]


def path_of(item):
    return f"/v1/{item['type']}/{quote(item['id'], safe='')}"


def state(item):
    a = item["attributes"]
    return a.get("appVersionState") or a.get("state") or a.get("appStoreState")


def verify_app(api, listing):
    """Finds the app by bundle ID, so that a wrong number in the listing can never point at another app."""
    found = one([a for a in api.list("/v1/apps", **{"filter[bundleId]": app.BUNDLE_ID}) if a["attributes"]["bundleId"] == app.BUNDLE_ID], f"Apple app with bundle ID {app.BUNDLE_ID}")
    check(found["id"] == listing["appId"], f"listing.json has app ID {listing['appId']}, but Apple's ID for {app.BUNDLE_ID} is {found['id']}")
    return found


# ---- comparing and updating ----

def version_key(text):
    parts = tuple(map(int, text.split(".")))
    return parts + (0,) * (3 - len(parts))


def find_version(api, root, listing, apply):
    versions = [v for v in api.list(root + "/appStoreVersions", **{"filter[platform]": "IOS"}) if v["attributes"]["platform"] == "IOS"]
    print("Versions at Apple:", ", ".join(f"{v['attributes']['versionString']} ({state(v)})" for v in versions) or "none")
    match = [v for v in versions if v["attributes"]["versionString"] == listing["version"]]
    if match:
        version = one(match, "matching iOS version")
        check(state(version) in EDITABLE, f"Version {listing['version']} cannot be edited ({state(version)})")
        return version
    check(all(version_key(v["attributes"]["versionString"]) < version_key(listing["version"]) for v in versions), f"Apple has no version {listing['version']}, but one that is the same or newer")
    check(not any(state(v) in EDITABLE | BUSY for v in versions), "Another iOS version is already in progress")
    if not apply:
        print(f"Would create editable version {listing['version']} with manual release.")
        return None
    created = api.request("POST", "/v1/appStoreVersions", {"data": {
        "type": "appStoreVersions", "attributes": {"platform": "IOS", "versionString": listing["version"], "releaseType": "MANUAL"},
        "relationships": {"app": {"data": {"type": "apps", "id": listing["appId"]}}}}})["data"]
    print(f"Created version {listing['version']} with manual release.")
    return created


def plan(api, root, listing, version):
    def localized(items, label):
        return one([x for x in items if x["attributes"]["locale"] == listing["locale"]], label)

    info = one([x for x in api.list(root + "/appInfos") if state(x) in EDITABLE], "editable app info")
    targets = ((localized(api.list(path_of(version) + "/appStoreVersionLocalizations"), "version localization"), listing["versionMetadata"]),
               (version, {"copyright": listing["copyright"]}),
               (localized(api.list(path_of(info) + "/appInfoLocalizations"), "app localization"), listing["appMetadata"]))
    changes = []
    for item, wanted in targets:
        changed = {k: v for k, v in wanted.items() if item["attributes"].get(k) != v}
        if changed:
            changes.append((item, changed))
    return changes


def short(value):
    text = json.dumps(value, ensure_ascii=False)
    return text if len(text) <= 120 else text[:117] + "..."


def sync(api, listing, apply=False):
    """Returns the version being prepared, or None when a preview finds that it does not exist yet."""
    root = path_of(verify_app(api, listing))
    version = find_version(api, root, listing, apply)
    if version is None:
        return None
    changes = plan(api, root, listing, version)  # everything is checked before the first write
    for item, wanted in changes:
        for name, value in sorted(wanted.items()):
            print(f"{item['type']}.{name}:\n  - {short(item['attributes'].get(name))}\n  + {short(value)}")
    if not changes:
        print("The listing already matches.")
    elif not apply:
        print("Preview only. Nothing was changed at Apple.")
    else:
        for item, wanted in changes:
            api.request("PATCH", path_of(item), {"data": {"type": item["type"], "id": item["id"], "attributes": wanted}})
            actual = api.request("GET", path_of(item))["data"]["attributes"]
            if any(actual.get(k) != v for k, v in wanted.items()):
                raise RuntimeError(f"Apple did not keep every change to {item['type']}. Look at it there, then run again.")
            print(f"Updated and read back {item['type']}.")
    return version


def main():
    import app_store_images
    mode = sys.argv[1]
    listing = load()
    images = os.environ.get("UPLOAD_SCREENSHOTS") == "true"
    requested = os.environ.get("APP_STORE_VERSION") or listing["version"]
    check(requested == listing["version"], f"Asked for version {requested}, but listing.json describes {listing['version']}")
    check(app.source_version() == listing["version"], "listing.json and the app project have different versions")
    screenshots = app_store_images.load(listing["version"]) + app_store_images.load_creatives(listing["version"]) if images else []
    print(f"The listing for {listing['version']} is valid" + (f", with {len(screenshots)} reviewed images." if images else "."))
    if mode == "validate":
        return
    check(mode in ("preview", "apply") and (mode == "apply" or not images), "Screenshots are only uploaded together with apply")
    with connect() as api:
        version = sync(api, listing, mode == "apply")
        if images:
            app_store_images.sync(api, listing, version, screenshots)
    print(f"Build, review details, category, age rating and price: see app_store_release.py. By hand: privacy answers, content rights, submission.\nhttps://appstoreconnect.apple.com/apps/{listing['appId']}")


def run(action):
    try:
        action()
    except (ValueError, RuntimeError, OSError, KeyError) as error:
        raise SystemExit(f"::error::{error}") from None


if __name__ == "__main__":
    run(main)
