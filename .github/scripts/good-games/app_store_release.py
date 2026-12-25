#!/usr/bin/env python3
"""Prepare what a review needs besides the listing: review notes, category, age rating, free price and one exact build.

python3 app_store_release.py preview|apply [BUILD]

Without apply it only reports. It never submits for review, releases, changes an existing price, category, rating answer or
territories, and never answers the privacy or content rights questions.
"""
from decimal import Decimal
import sys

import app
import app_store
from app_store import check, one, path_of, state

NOTES = app.ROOT / "appstore/review-notes.md"
CONTACT = ("contactFirstName", "contactLastName", "contactPhone", "contactEmail")
# The owner's other apps, whose review contact is reused so that it never has to be in this public repository.
SIBLINGS = ("com.phillipfisher.goodfamily", "com.phillipfisher.goodpixel")
CATEGORY = {"primaryCategory": "GAMES", "primarySubcategoryOne": "GAMES_FAMILY"}
# Facts about the app: an offline drawing game without any of these. Only fields that Apple still offers are sent.
RATING = {
    **dict.fromkeys(("advertising", "gambling", "lootBox", "messagingAndChat", "ageAssurance", "sharedLocation", "healthOrWellnessTopics", "parentalControls",
                     "datingAndRelationships", "socialMedia", "socialMediaAgeRestricted", "unrestrictedWebAccess", "userGeneratedContent"), False),
    **dict.fromkeys(("alcoholTobaccoOrDrugUseOrReferences", "contests", "gamblingSimulated", "gunsOrOtherWeapons", "medicalOrTreatmentInformation",
                     "profanityOrCrudeHumor", "sexualContentGraphicAndNudity", "sexualContentOrNudity", "horrorOrFearThemes", "matureOrSuggestiveThemes",
                     "violenceCartoonOrFantasy", "violenceRealisticProlongedGraphicOrSadistic", "violenceRealistic"), "NONE")}


def optional(api, path):
    try:
        return api.request("GET", path).get("data")
    except RuntimeError as error:
        if "HTTP 404" not in str(error):
            raise
        return None


def link(kind, identifier):
    return {"data": {"type": kind, "id": identifier}}


def patch(api, item, attributes, apply, label):
    changed = {k: v for k, v in attributes.items() if item["attributes"].get(k) != v}
    if not changed:
        print(f"{label}: already right.")
    elif not apply:
        print(f"{label}: would set {', '.join(sorted(changed))}.")
    else:
        api.request("PATCH", path_of(item), {"data": {"type": item["type"], "id": item["id"], "attributes": changed}})
        print(f"{label}: set {', '.join(sorted(changed))}.")


def category(api, info, apply):
    current = {name: (optional(api, f"{path_of(info)}/{name}") or {}).get("id") for name in CATEGORY}
    if current["primaryCategory"]:
        print(f"Category: {current} is kept.")
    elif not apply:
        print(f"Category: would set {CATEGORY}.")
    else:
        api.request("PATCH", path_of(info), {"data": {"type": "appInfos", "id": info["id"], "relationships": {name: link("appCategories", value) for name, value in CATEGORY.items()}}})
        check((optional(api, path_of(info) + "/primaryCategory") or {}).get("id") == CATEGORY["primaryCategory"], "Apple did not keep the category")
        print(f"Category: set {CATEGORY}.")


def rating(api, info, apply):
    path = path_of(info) + "/ageRatingDeclaration"
    item = api.request("GET", path)["data"]
    answers = item["attributes"]
    for k, v in RATING.items():
        if answers.get(k) not in (None, v):
            print(f"Age rating: the owner's answer {k} = {answers[k]} is kept (expected {v}).")
    wanted = {k: v for k, v in RATING.items() if k in answers and answers[k] is None}
    patch(api, item, wanted, apply, "Age rating")
    after = api.request("GET", path)["data"]["attributes"]
    if apply:
        check(all(after.get(k) == v for k, v in wanted.items()), "Apple did not keep the age rating")
    print("Age rating fields not managed here:", {k: v for k, v in after.items() if k not in RATING})


def contact(api):
    for bundle in SIBLINGS:
        for found in api.list("/v1/apps", **{"filter[bundleId]": bundle}):
            for version in api.list(path_of(found) + "/appStoreVersions", **{"filter[platform]": "IOS"}):
                detail = optional(api, path_of(version) + "/appStoreReviewDetail")
                if found["attributes"]["bundleId"] == bundle and detail and all(detail["attributes"].get(k) for k in CONTACT):
                    return {k: detail["attributes"][k] for k in CONTACT}
    return {}


def review(api, version, apply):
    path = path_of(version) + "/appStoreReviewDetail"
    wanted = {"notes": NOTES.read_text(encoding="utf-8").strip(), "demoAccountRequired": False}
    detail = optional(api, path)
    current = detail["attributes"] if detail else {}
    if not all(current.get(k) for k in CONTACT):
        wanted.update({k: v for k, v in contact(api).items() if not current.get(k)})
    if detail:
        patch(api, detail, wanted, apply, "Review details")
    elif not apply:
        print(f"Review details: would create {', '.join(sorted(wanted))}.")
    else:
        api.request("POST", "/v1/appStoreReviewDetails", {"data": {"type": "appStoreReviewDetails", "attributes": wanted, "relationships": {"appStoreVersion": link("appStoreVersions", version["id"])}}})
        print("Review details: created.")
    if apply:
        after = api.request("GET", path)["data"]["attributes"]
        check(all(after.get(k) == v for k, v in wanted.items()), "Apple did not keep the review details")
        print("Review contact complete:", all(after.get(k) for k in CONTACT))


def price(api, root, versions, apply):
    """Sets the first price of an app that was never released to free. An existing price is only reported."""
    schedule = optional(api, root + "/appPriceSchedule")
    prices = optional(api, path_of(schedule) + "/manualPrices?limit=50&include=appPricePoint") if schedule else None
    if prices:
        points = {p["relationships"]["appPricePoint"]["data"]["id"] for p in prices}
        body = api.request("GET", path_of(schedule) + "/manualPrices?limit=50&include=appPricePoint")
        amounts = {p["id"]: p["attributes"]["customerPrice"] for p in body.get("included", []) if p["type"] == "appPricePoints"}
        check(points <= set(amounts), "Apple did not explain every price")
        check(all(Decimal(amounts[p]) == 0 for p in points), "The app has a price that is not free. Look at it in App Store Connect; nothing was changed")
        print("Price: free.")
        return
    check(not schedule or not optional(api, path_of(schedule) + "/baseTerritory"), "There is a price schedule without readable prices. Look at it in App Store Connect")
    check(all(state(v) in app_store.EDITABLE for v in versions), "There is no price, but the app was already released")
    if not apply:
        print("Price: would set free.")
        return
    free = one([p for p in api.list(root + "/appPricePoints", **{"filter[territory]": "USA"}) if Decimal(p["attributes"]["customerPrice"]) == 0], "free price")
    api.request("POST", "/v1/appPriceSchedules", {
        "data": {"type": "appPriceSchedules", "relationships": {"app": link("apps", root.rsplit("/", 1)[1]), "baseTerritory": link("territories", "USA"),
                                                                "manualPrices": {"data": [{"type": "appPrices", "id": "${free}"}]}}},
        "included": [{"type": "appPrices", "id": "${free}", "attributes": {"startDate": None, "endDate": None}, "relationships": {"appPricePoint": link("appPricePoints", free["id"])}}]})
    check(optional(api, root + "/appPriceSchedule"), "Apple did not keep the price")
    print("Price: set free.")


def report(api, root, found):
    info = optional(api, root + "/appAvailabilityV2")
    if info:
        places = api.list(f"/v2/appAvailabilities/{info['id']}/territoryAvailabilities")
        print(f"Availability: {sum(p['attributes'].get('available') is True for p in places)} of {len(places)} territories.")
    else:
        print("Availability: NOT SET. Choose the territories in App Store Connect.")
    print("Content rights answer:", found["attributes"].get("contentRightsDeclaration") or "NOT SET. Answer it in App Store Connect.")
    print("App privacy answers cannot be read here. Check them in App Store Connect.")


def build(api, listing, version, number, apply):
    """Only the exact build that was asked for, and only when it is the newest usable one of this version."""
    prerelease = one([p for p in api.list("/v1/preReleaseVersions", **{"filter[app]": listing["appId"], "filter[platform]": "IOS", "filter[version]": listing["version"]})
                      if p["attributes"]["version"] == listing["version"]], "TestFlight version")
    builds = api.list("/v1/builds", **{"filter[app]": listing["appId"], "filter[preReleaseVersion]": prerelease["id"], "sort": "-uploadedDate"})
    for b in builds:
        a = b["attributes"]
        print(f"TestFlight {listing['version']} ({a['version']}): {a['processingState']}, expired {a['expired']}, {a.get('buildAudienceType')}, uploaded {a['uploadedDate']}")
    wanted = one([b for b in builds if b["attributes"]["version"] == number], f"build {number}")
    a = wanted["attributes"]
    check(a["processingState"] == "VALID" and a["expired"] is False and a.get("buildAudienceType") != "INTERNAL_ONLY", f"Build {number} cannot be used for review")
    check(builds[0]["id"] == wanted["id"], "A newer build exists. Nothing was changed")
    path = path_of(version) + "/relationships/build"
    current = (api.request("GET", path).get("data") or {}).get("id")
    if current != wanted["id"]:
        if not apply:
            print(f"Build: would choose {number}.")
            return
        api.request("PATCH", path, link("builds", wanted["id"]))
        check((api.request("GET", path).get("data") or {}).get("id") == wanted["id"], "Apple did not keep the build")
    print(f"Build: {listing['version']} ({number}) is chosen for review.")


def main():
    mode, number = sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else ""
    check(mode in ("preview", "apply"), "Expected preview or apply")
    apply, listing = mode == "apply", app_store.load()
    with app_store.connect() as api:
        found = app_store.verify_app(api, listing)
        root = path_of(found)
        versions = [v for v in api.list(root + "/appStoreVersions", **{"filter[platform]": "IOS"}) if v["attributes"]["platform"] == "IOS"]
        version = one([v for v in versions if v["attributes"]["versionString"] == listing["version"]], "matching iOS version")
        check(state(version) in app_store.EDITABLE, f"Version {listing['version']} cannot be edited ({state(version)})")
        info = one([x for x in api.list(root + "/appInfos") if state(x) in app_store.EDITABLE], "editable app info")
        print(f"Version {listing['version']}: {state(version)}, release {version['attributes'].get('releaseType')}")
        problems = []
        steps = [lambda: patch(api, version, {"releaseType": "MANUAL"}, apply, "Release"), lambda: category(api, info, apply), lambda: rating(api, info, apply),
                 lambda: review(api, version, apply), lambda: price(api, root, versions, apply), lambda: report(api, root, found)]
        if number:
            steps.append(lambda: build(api, listing, version, number, apply))
        for step in steps:
            try:
                step()
            except (ValueError, RuntimeError) as error:
                problems.append(str(error))
                print(f"::error::{error}")
        check(not problems, f"{len(problems)} item(s) need attention")
    print(f"Nothing was submitted.\nhttps://appstoreconnect.apple.com/apps/{listing['appId']}")


if __name__ == "__main__":
    app_store.run(main)
