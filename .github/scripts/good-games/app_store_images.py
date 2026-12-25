"""Upload reviewed screenshots and artwork to the asset library and place them on the version. Never deletes anything."""
import hashlib
import json
import struct
import time
from urllib.parse import urlsplit
from urllib.request import Request, build_opener

import app
import app_store
from app_store import check, one, path_of

ASSETS = app.ROOT / "appstore/assets"
# Apple requires the large iPhone display and the 13-inch iPad; smaller ones reuse them.
SIZES = {"iphone": (1320, 2868), "ipad": (2048, 2732)}
PLACEMENT = "APP_SCREENSHOT"
CATEGORY = "APP_SCREENSHOTS_AND_PREVIEWS"
ARTWORK = "CREATIVE_ASSETS"
# Search comes first: Apple may otherwise put the universal header there too.
CREATIVES = {"search": ("APP_STORE_SEARCH_RESULTS_ASSET", (3840, 2560)), "header": ("PRODUCT_PAGE_HEADER_ASSET", (5244, 2950))}
READY = {"PREPARE_FOR_SUBMISSION", "READY_FOR_REVIEW", "WAITING_FOR_REVIEW", "IN_REVIEW", "ACCEPTED", "APPROVED"}


def png_size(content):
    """The size of an opaque RGB PNG; Apple refuses transparency."""
    check(content[:16] == b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" and content[24:26] == b"\x08\x02", "Screenshots must be 8-bit RGB PNG files without transparency")
    return struct.unpack(">II", content[16:24])


def load(version, folder=ASSETS):
    """Only files that provenance.json records as reviewed, for this version, and unchanged since."""
    check((folder / "provenance.json").is_file(), "No reviewed screenshots yet; see appstore/README.md")
    records = json.loads((folder / "provenance.json").read_text(encoding="utf-8"))
    images = []
    for device, size in SIZES.items():
        files = sorted((folder / device).glob("*.png"))
        check(1 <= len(files) <= 10, f"Expected 1 to 10 {device} screenshots, found {len(files)}")
        for file in files:
            content, key = file.read_bytes(), f"{device}/{file.name}"
            digest, record = hashlib.sha256(content).hexdigest(), records.get(key, {})
            check(record.get("sha256") == digest, f"{key} differs from its reviewed copy")
            check(record.get("version") == version, f"{key} shows version {record.get('version')}, not {version}")
            check(png_size(content) == size, f"{key} must be {size[0]}x{size[1]}")
            images.append({"file": file.name, "content": content, "size": size, "device": device, "name": f"GoodDraw-{digest[:24]}-{file.stem[:40]}"})
    check(set(records) == {f"{i['device']}/{i['file']}" for i in images}, "provenance.json lists files that are not there")
    return images


def load_creatives(version, folder=ASSETS):
    """The reviewed header and search results image, or nothing when there are none yet."""
    file = folder / "creative.json"
    if not file.is_file():
        return []
    record = json.loads(file.read_text(encoding="utf-8"))
    check(record["version"] == version and set(record["images"]) == set(CREATIVES), "creative.json must describe the header and the search image of this version")
    images = []
    for device, (placement, size) in CREATIVES.items():
        content = (folder / "creative" / f"{device}.png").read_bytes()
        digest = hashlib.sha256(content).hexdigest()
        check(record["images"][device] == digest, f"{device}.png differs from its reviewed copy")
        check(png_size(content) == size, f"{device}.png must be {size[0]}x{size[1]}")
        images.append({"file": f"GoodDraw-{device}.png", "content": content, "size": size, "device": device, "placement": placement, "category": ARTWORK, "name": f"GoodDraw-{digest[:24]}-{device}"})
    return images


def target(catalog, image):
    """The one placement group Apple's own catalog offers for this device and size."""
    width, height = image["size"]
    placement, category = image.get("placement", PLACEMENT), image.get("category", CATEGORY)
    specs = {s["specId"] for s in catalog["imageSpecs"]
             if s["dimensions"]["minWidth"] <= width <= s["dimensions"]["maxWidth"] and s["dimensions"]["minHeight"] <= height <= s["dimensions"]["maxHeight"]
             and any(x.lower().lstrip(".") == "png" for x in s["fileExtensions"]) and len(image["content"]) <= s["maxFileSize"]}
    feature = one([f for f in catalog["features"] if f["featureId"] == "APP_STORE_VERSIONS"], "store version feature")
    limits = {g: l["maxCount"] for p in feature["placementPolicies"] if p["placementType"] == placement for l in p["groupLimits"] for g in l["groupIds"]}
    kind = one([t for t in catalog["placementTypes"] if t["placementTypeId"] == placement and category in t["acceptsAssetCategories"]], f"{placement} placement")
    groups = {m["placementGroupId"]: specs & set(m["specs"]) for m in kind["specMappings"]
              if m["placementGroupId"] in limits and (m["placementGroupId"] == "DEFAULT_PROFILE" if category == ARTWORK else image["device"].upper() in m["placementGroupId"]) and specs & set(m["specs"])}
    if len(groups) > 1:
        preferred = ("IPHONE_DYNAMIC_ISLAND_LARGE",) if image["device"] == "iphone" else ("LARGE", "13")
        groups = {g: s for g, s in groups.items() if any(p in g for p in preferred)}
    group = one(list(groups), f"Apple placement for {image['device']} {width}x{height}")
    return group, groups[group], limits[group]


def upload(content, operations):
    end = 0
    for o in sorted(operations, key=lambda o: o["offset"]):
        check(o["offset"] == end and o["length"] > 0, "Invalid upload ranges")
        end += o["length"]
    check(end == len(content) and end, "The upload ranges do not cover the file")
    opener = build_opener(app_store.NoRedirect())
    for o in operations:
        url, headers = urlsplit(o["url"]), {h["name"]: h["value"] for h in o["requestHeaders"]}
        check(url.scheme == "https" and (url.hostname or "").endswith(".apple.com") and not url.username and o["method"] == "PUT", "Unexpected upload address")
        check(not {h.lower() for h in headers} & {"authorization", "cookie"}, "Unexpected upload header")
        try:
            with opener.open(Request(o["url"], data=content[o["offset"]:o["offset"] + o["length"]], headers=headers, method="PUT"), timeout=60):
                pass
        except OSError:
            raise RuntimeError("Uploading image data failed; run again to resume") from None


def data(kind, attributes, relationships=None, identifier=None):
    body = {"type": kind, "attributes": attributes}
    if relationships:
        body["relationships"] = {name: {"data": {"type": t, "id": i}} for name, (t, i) in relationships.items()}
    if identifier:
        body["id"] = identifier
    return {"data": body}


def store(api, library, image, existing):
    """Uploads the image, or finds the copy an earlier run uploaded."""
    match = [x for x in existing if x["attributes"].get("referenceName") == image["name"]]
    check(len(match) <= 1, "Duplicate images at Apple")
    item = api.request("GET", path_of(match[0]))["data"] if match else api.request("POST", "/v1/appAssetLibraryImages", data(
        "appAssetLibraryImages", {"fileName": image["file"], "fileSize": len(image["content"]), "category": image.get("category", CATEGORY), "referenceName": image["name"]},
        {"assetLibrary": ("appAssetLibraries", library["id"])}))["data"]
    check(item["attributes"]["fileSize"] == len(image["content"]), "An image with this name differs at Apple")
    if item["attributes"]["state"] == "AWAITING_UPLOAD":
        upload(image["content"], item["attributes"]["uploadOperations"])
        api.request("PATCH", path_of(item), data("appAssetLibraryImages", {"uploaded": True}, identifier=item["id"]))
    return item


def wait_ready(api, item, image, specs):
    deadline = time.monotonic() + 240
    while time.monotonic() < deadline:
        a = api.request("GET", path_of(item))["data"]["attributes"]
        if a["state"] in READY:
            check(a.get("specId") in specs, f"Apple read {image['file']} as another size")
            return
        check(a["state"] in {"UPLOAD_COMPLETE", "AWAITING_UPLOAD"}, f"Apple reports {a['state']} for {image['file']}")
        time.sleep(5)
    raise RuntimeError("Apple is still processing the images; run again later to resume")


def placed(api, localization, placement, group):
    items = api.list(path_of(localization) + "/placements", **{"filter[placementType]": placement, "filter[placementGroup]": group, "sort": "placementGroupPosition", "include": "image"})
    return [(p["id"], p.get("relationships", {}).get("image", {}).get("data", {}).get("id")) for p in items]


def sync(api, listing, version, images):
    root = f"/v1/apps/{listing['appId']}"
    localization = one([x for x in api.list(path_of(version) + "/appStoreVersionLocalizations") if x["attributes"]["locale"] == listing["locale"]], "version localization")
    library = api.request("GET", root + "/assetLibrary")["data"]
    catalog = one(api.request("GET", "/v1/appAssetLibraryRefData?filter%5Bfeatures%5D=APP_STORE_VERSIONS")["data"], "asset catalog")["attributes"]
    existing = api.list(path_of(library) + "/images")
    names = {x["id"]: x["attributes"].get("referenceName") for x in existing}

    groups = {}
    for image in images:
        group, specs, limit = target(catalog, image)
        groups.setdefault((image.get("placement", PLACEMENT), group), (limit, []))[1].append((image, specs))
    # Check every group before changing any.
    for (placement, group), (limit, members) in groups.items():
        check(len(members) <= limit, f"Apple allows {limit} images in {group}")
        wanted = {i["name"] for i, _ in members}
        others = [i for _, i in placed(api, localization, placement, group) if names.get(i) not in wanted]
        check(not others, f"{placement} {group} already shows {len(others)} other images. Remove those in App Store Connect first; nothing was changed")

    ids = {}
    for _, members in groups.values():
        for image, specs in members:
            item = store(api, library, image, existing)
            wait_ready(api, item, image, specs)
            ids[image["name"]] = item["id"]
    for (placement, group), (_, members) in groups.items():
        current = {i: p for p, i in placed(api, localization, placement, group)}
        order = []
        for image, _ in members:
            i = ids[image["name"]]
            order.append(current.get(i) or api.request("POST", "/v1/appAssetLibraryPlacements", data(
                "appAssetLibraryPlacements", {"placementType": placement, "placementGroup": group},
                {"image": ("appAssetLibraryImages", i), "appStoreVersionLocalization": ("appStoreVersionLocalizations", localization["id"])}))["data"]["id"])
        if [p for p, _ in placed(api, localization, placement, group)] != order:
            body = data("appAssetLibraryPlacementOrderingRequests", {"placementGroup": group}, {"appStoreVersionLocalization": ("appStoreVersionLocalizations", localization["id"])})
            body["data"]["relationships"]["orderedPlacements"] = {"data": [{"type": "appAssetLibraryPlacements", "id": p} for p in order]}
            api.request("POST", "/v1/appAssetLibraryPlacementOrderingRequests", body)
        if [p for p, _ in placed(api, localization, placement, group)] != order:
            raise RuntimeError(f"Apple does not show the images of {placement} {group} in the right order")
        print(f"Placed and read back {len(order)} images in {placement} {group}.")
