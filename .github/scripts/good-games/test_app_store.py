import contextlib
import copy
import hashlib
import io
import json
from pathlib import Path
import struct
import subprocess
import tempfile
import unittest
from unittest import mock

import app
import app_store
import app_store_images as images
import app_store_release as release
import ios_delivery
import ios_version
import promote_screenshots

APP = "1234567890"


def item(kind, identifier, **attributes):
    return {"type": kind, "id": identifier, "attributes": attributes}


class FakeApple:
    """Remembers writes, so that tests can prove a preview made none."""

    def __init__(self, state="PREPARE_FOR_SUBMISSION", version="1.0.0"):
        self.app = item("apps", APP, bundleId=app.BUNDLE_ID)
        self.version = item("appStoreVersions", "v", platform="IOS", versionString=version, appVersionState=state, copyright="")
        self.text = item("appStoreVersionLocalizations", "vl", locale="en-US", description="Old")
        self.info = item("appInfos", "i", state="PREPARE_FOR_SUBMISSION")
        self.info_text = item("appInfoLocalizations", "il", locale="en-US", privacyChoicesUrl="keep")
        self.writes, self.forget = [], False

    def list(self, path, **_):
        return {"/v1/apps": [self.app], f"/v1/apps/{APP}/appStoreVersions": [self.version], f"/v1/apps/{APP}/appInfos": [self.info],
                "/v1/appStoreVersions/v/appStoreVersionLocalizations": [self.text], "/v1/appInfos/i/appInfoLocalizations": [self.info_text]}[path]

    def request(self, method, path, payload=None):
        if method != "GET":
            self.writes.append((method, path))
        if method == "POST":
            self.version = item("appStoreVersions", "v", appVersionState="PREPARE_FOR_SUBMISSION", **payload["data"]["attributes"])
            return {"data": self.version}
        found = next(x for x in (self.version, self.text, self.info_text) if app_store.path_of(x) == path)
        if method == "PATCH" and not self.forget:
            found["attributes"].update(payload["data"]["attributes"])
        return {"data": found}


class ListingTests(unittest.TestCase):
    def setUp(self):
        data = json.loads(app_store.LISTING.read_text(encoding="utf-8"))
        self.listing = app_store.validate({**data, "appId": APP, "version": "1.0.0"})
        self.api = FakeApple()

    def sync(self, apply=False):
        with contextlib.redirect_stdout(io.StringIO()) as out:
            app_store.sync(self.api, self.listing, apply)
        return out.getvalue()

    def refuses(self, apply=True):
        with self.assertRaises((ValueError, RuntimeError)):
            self.sync(apply)

    def test_preview_writes_nothing(self):
        self.assertIn("Nothing was changed", self.sync())
        self.assertEqual(self.api.writes, [])

    def test_apply_reads_back_and_repeats_safely(self):
        self.sync(True)
        self.assertEqual([m for m, _ in self.api.writes], ["PATCH"] * 3)
        self.assertEqual(self.api.info_text["attributes"]["privacyChoicesUrl"], "keep")
        self.assertIn("already matches", self.sync(True))
        self.assertEqual(len(self.api.writes), 3)

    def test_lost_change_is_reported(self):
        self.api.forget = True
        self.refuses()

    def test_wrong_app_is_refused(self):
        self.listing["appId"] = "9999999999"
        self.refuses()
        self.api.app["attributes"]["bundleId"] = "com.example.other"
        self.refuses()
        self.assertEqual(self.api.writes, [])

    def test_live_or_reviewed_version_is_refused(self):
        for state in ("READY_FOR_SALE", "IN_REVIEW"):
            self.api = FakeApple(state)
            self.refuses()
            self.assertEqual(self.api.writes, [])

    def test_new_version_only_when_applied_and_free(self):
        self.api = FakeApple("READY_FOR_SALE", "0.9.0")
        self.assertIn("Would create", self.sync())
        self.assertEqual(self.api.writes, [])
        self.sync(True)
        self.assertEqual(self.api.version["attributes"]["releaseType"], "MANUAL")
        for state, version in (("PREPARE_FOR_SUBMISSION", "0.9.0"), ("READY_FOR_SALE", "2.0.0"), ("READY_FOR_SALE", "1.0")):
            self.api = FakeApple(state, version)
            self.refuses()
            self.assertEqual(self.api.writes, [])

    def test_bad_listings(self):
        def bad(change):
            data = copy.deepcopy(self.listing)
            change(data)
            with self.assertRaises(ValueError):
                app_store.validate(data)

        bad(lambda d: d.update(bundleId="com.phillipfisher.goodpixel"))
        bad(lambda d: d["appMetadata"].update(name="a" * 31))
        bad(lambda d: d["appMetadata"].update(releaseType="AFTER_APPROVAL"))
        bad(lambda d: d["versionMetadata"].update(keywords="a, b"))
        bad(lambda d: d["versionMetadata"].update(supportUrl="https://phillipfisher.github.io/GoodPixel.Website/support/"))
        bad(lambda d: d["versionMetadata"].pop("description"))

    def test_token(self):
        with tempfile.TemporaryDirectory() as folder:
            key = Path(folder) / "key.pem"
            subprocess.run(["openssl", "ecparam", "-name", "prime256v1", "-genkey", "-noout", "-out", str(key)], check=True)
            self.assertEqual([len(p) > 0 for p in app_store.Apple("issuer", "key", key).token().split(".")], [True] * 3)

    def test_never_leaves_apple(self):
        with self.assertRaises(ValueError):
            app_store.Apple("issuer", "key", None).request("GET", "https://example.com/v1/apps")


class BuildTests(unittest.TestCase):
    def test_build_number_is_above_apples(self):
        self.assertEqual(ios_version.next_build([], 1, 1), "1.1")
        self.assertEqual(ios_version.next_build(["1.1", "7.2"], 3, 1), "8.1")
        self.assertEqual(ios_version.next_build(["2.1"], 9, 2), "9.2")

    def test_delivery_needs_apples_success(self):
        self.assertTrue(ios_delivery.accepted(0, {"success-message": "No errors uploading"}))
        self.assertFalse(ios_delivery.accepted(0, {}))
        self.assertFalse(ios_delivery.accepted(1, {"success-message": "x"}))
        self.assertFalse(ios_delivery.accepted(0, {"success-message": "x", "product-errors": [{"code": 1}]}))


def png(size, color=2):
    return b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" + struct.pack(">II", *size) + bytes([8, color]) + b"rest"


class ImageTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.captures = {}
        for device, size in images.SIZES.items():
            folder = self.captures[device] = self.root / ("capture-" + device)
            (folder / "store").mkdir(parents=True)
            (folder / "store/01-menu.png").write_bytes(png(size))
            digest = hashlib.sha256(png(size)).hexdigest()
            (folder / "capture.json").write_text(json.dumps({"device": device, "errors": [], "version": "1.0.0", "sourceSha": "abc", "files": [{"path": "store/01-menu.png", "sha256": digest}]}))
        self.assets = self.root / "assets"

    def test_promoted_files_load_and_changed_ones_do_not(self):
        promote_screenshots.promote("1", self.captures, set(), self.assets)
        self.assertEqual(len(images.load("1.0.0", self.assets)), 2)
        with self.assertRaises(ValueError):
            images.load("1.0.1", self.assets)
        (self.assets / "ipad/01-menu.png").write_bytes(png((2048, 2732)) + b"!")
        with self.assertRaises(ValueError):
            images.load("1.0.0", self.assets)

    def test_failed_capture_cannot_be_promoted(self):
        report = json.loads((self.captures["ipad"] / "capture.json").read_text())
        (self.captures["ipad"] / "capture.json").write_text(json.dumps({**report, "errors": ["x"]}))
        with self.assertRaises(ValueError):
            promote_screenshots.promote("1", self.captures, set(), self.assets)
        self.assertFalse(self.assets.exists())

    def test_transparent_png_is_refused(self):
        with self.assertRaises(ValueError):
            images.png_size(png((1, 1), 6))

    def catalog(self, groups):
        return {"imageSpecs": [{"specId": "s", "dimensions": {"minWidth": 1320, "maxWidth": 1320, "minHeight": 2868, "maxHeight": 2868}, "fileExtensions": ["png"], "maxFileSize": 10 ** 7}],
                "features": [{"featureId": "APP_STORE_VERSIONS", "placementPolicies": [{"placementType": images.PLACEMENT, "groupLimits": [{"groupIds": groups, "maxCount": 10}]}]}],
                "placementTypes": [{"placementTypeId": images.PLACEMENT, "acceptsAssetCategories": [images.CATEGORY], "specMappings": [{"placementGroupId": g, "specs": ["s"]} for g in groups]}]}

    def test_placement_must_be_unambiguous(self):
        image = {"size": (1320, 2868), "device": "iphone", "content": b"x"}
        self.assertEqual(images.target(self.catalog(["IPHONE_DYNAMIC_ISLAND_LARGE_PROFILE", "IPAD_LARGE", "IPHONE_OLD"]), image)[0], "IPHONE_DYNAMIC_ISLAND_LARGE_PROFILE")
        for groups in (["IPAD_LARGE"], ["IPHONE_A", "IPHONE_B"]):
            with self.assertRaises(ValueError):
                images.target(self.catalog(groups), image)

    def test_other_screenshots_are_left_alone(self):
        image = {"size": (1320, 2868), "device": "iphone", "content": b"x", "name": "new", "file": "a.png"}
        api = mock.Mock()
        api.request.side_effect = [{"data": item("appAssetLibraries", "l")}, {"data": [item("ref", "r", **self.catalog(["IPHONE_X"]))]}]
        api.list.side_effect = [[item("appStoreVersionLocalizations", "vl", locale="en-US")], [item("appAssetLibraryImages", "old", referenceName="hers")],
                                [{"id": "p", "relationships": {"image": {"data": {"id": "old"}}}}]]
        with self.assertRaisesRegex(ValueError, "nothing was changed"):
            images.sync(api, {"appId": APP, "locale": "en-US"}, item("appStoreVersions", "v"), [image])
        self.assertTrue(all(c.args[0] == "GET" for c in api.request.call_args_list))

    def test_upload_stays_at_apple_and_covers_the_file(self):
        part = {"offset": 0, "length": 3, "method": "PUT", "requestHeaders": [], "url": "https://example.com/x"}
        for operations in ([part], [{**part, "length": 2}], []):
            with self.assertRaises(ValueError):
                images.upload(b"123", operations)


class CreativeTests(unittest.TestCase):
    def test_artwork_must_match_its_reviewed_copy(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            self.assertEqual(images.load_creatives("1.0", folder), [])
            (folder / "creative").mkdir()
            hashes = {}
            for name, (_, size) in images.CREATIVES.items():
                (folder / f"creative/{name}.png").write_bytes(png(size))
                hashes[name] = hashlib.sha256(png(size)).hexdigest()
            (folder / "creative.json").write_text(json.dumps({"version": "1.0", "images": hashes}))
            self.assertEqual([i["device"] for i in images.load_creatives("1.0", folder)], ["search", "header"])
            (folder / "creative/header.png").write_bytes(png((5244, 2950)) + b"!")
            with self.assertRaises(ValueError):
                images.load_creatives("1.0", folder)


class ReleaseTests(unittest.TestCase):
    """The review preparation must read before it writes, and keep what the owner already chose."""

    def builds(self, *found):
        api = mock.Mock()
        api.list.side_effect = [[item("preReleaseVersions", "p", version="1.0")],
                                [item("builds", n, version=n, processingState=s, expired=e, buildAudienceType="APP_STORE_ELIGIBLE", uploadedDate="d") for n, s, e in found]]
        chosen = {"id": None}

        def request(method, path, body=None):
            if method == "PATCH":
                chosen["id"] = body["data"]["id"]
            return {"data": {"id": chosen["id"]} if chosen["id"] else None}
        api.request.side_effect = request
        return api, chosen

    def choose(self, api, number, apply=True):
        release.build(api, {"appId": APP, "version": "1.0"}, item("appStoreVersions", "v"), number, apply)

    def test_only_the_newest_usable_build_is_chosen(self):
        api, chosen = self.builds(("2.1", "VALID", False), ("1.1", "VALID", False))
        self.choose(api, "2.1")
        self.assertEqual(chosen["id"], "2.1")
        for number, found in (("1.1", [("2.1", "VALID", False), ("1.1", "VALID", False)]), ("2.1", [("2.1", "PROCESSING", False)]), ("2.1", [("2.1", "VALID", True)]), ("3.1", [("2.1", "VALID", False)])):
            api, chosen = self.builds(*found)
            with self.assertRaises(ValueError):
                self.choose(api, number)
            self.assertIsNone(chosen["id"])

    def test_preview_changes_nothing(self):
        api, chosen = self.builds(("2.1", "VALID", False))
        self.choose(api, "2.1", apply=False)
        release.patch(api, item("x", "1", a=1), {"a": 2}, False, "x")
        self.assertIsNone(chosen["id"])
        self.assertTrue(all(c.args[0] == "GET" for c in api.request.call_args_list))

    def test_existing_category_is_kept(self):
        api = mock.Mock()
        api.request.return_value = {"data": {"id": "EDUCATION"}}
        release.category(api, item("appInfos", "i"), True)
        self.assertTrue(all(c.args[0] == "GET" for c in api.request.call_args_list))

    def test_only_missing_rating_answers_are_filled(self):
        answers = {"parentalControls": True, "gambling": None}
        api = mock.Mock()

        def request(method, path, body=None):
            if method == "PATCH":
                answers.update(body["data"]["attributes"])
            return {"data": item("ageRatingDeclarations", "r", **answers)}
        api.request.side_effect = request
        release.rating(api, item("appInfos", "i"), True)
        self.assertEqual(answers, {"parentalControls": True, "gambling": False})

    def test_first_price_is_never_set_on_a_released_app(self):
        api = mock.Mock()
        api.request.return_value = {"data": None}
        with self.assertRaisesRegex(ValueError, "already released"):
            release.price(api, "/v1/apps/1", [item("appStoreVersions", "v", appVersionState="READY_FOR_DISTRIBUTION")], True)
        self.assertTrue(all(c.args[0] == "GET" for c in api.request.call_args_list))

    def test_a_paid_app_is_reported_and_not_changed(self):
        api = mock.Mock()
        prices = {"data": [{"id": "p", "relationships": {"appPricePoint": {"data": {"id": "pp"}}}}], "included": [item("appPricePoints", "pp", customerPrice="1.99")]}
        api.request.side_effect = lambda method, path, body=None: prices if "manualPrices" in path else {"data": item("appPriceSchedules", "s")}
        with self.assertRaisesRegex(ValueError, "not free"):
            release.price(api, "/v1/apps/1", [], True)
        self.assertTrue(all(c.args[0] == "GET" for c in api.request.call_args_list))

if __name__ == "__main__":
    unittest.main()
