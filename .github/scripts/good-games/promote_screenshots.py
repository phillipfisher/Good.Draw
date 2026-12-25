#!/usr/bin/env python3
"""Copy screenshots you have looked at from a downloaded Screenshot Maker run into appstore/assets.

python3 .github/scripts/good-games/promote_screenshots.py RUN_ID IPHONE_FOLDER IPAD_FOLDER [names...]

Replaces the current set. Without names, takes every store image.
"""
import hashlib
import json
from pathlib import Path
import shutil
import sys

import app_store_images as images


def promote(run, folders, names, target=images.ASSETS):
    records, copies = {}, []
    for device, folder in folders.items():
        report = json.loads((folder / "capture.json").read_text(encoding="utf-8"))
        images.check(report["device"] == device and not report["errors"], f"{folder} is not a complete {device} capture")
        hashes = {f["path"]: f["sha256"] for f in report["files"]}
        for file in sorted((folder / "store").glob("*.png")):
            if names and file.stem not in names:
                continue
            digest = hashlib.sha256(file.read_bytes()).hexdigest()
            images.check(hashes.get(f"store/{file.name}") == digest, f"{file.name} changed after the capture")
            records[f"{device}/{file.name}"] = {"sha256": digest, "version": report["version"], "sourceSha": report["sourceSha"], "run": run}
            copies.append((file, target / device / file.name))
    images.check(copies, "No screenshots found")
    for device in folders:
        shutil.rmtree(target / device, ignore_errors=True)
        (target / device).mkdir(parents=True)
    for source, destination in copies:
        shutil.copyfile(source, destination)
    (target / "provenance.json").write_text(json.dumps(records, indent=2) + "\n", encoding="utf-8")
    return records


if __name__ == "__main__":
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    done = promote(sys.argv[1], {"iphone": Path(sys.argv[2]), "ipad": Path(sys.argv[3])}, set(sys.argv[4:]))
    print(f"Copied {len(done)} screenshots.")
