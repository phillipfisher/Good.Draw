"""Turn Apple's upload answer into artifacts/ios/delivery.json. Fails unless Apple accepted the build."""
import hashlib
import json
import os
from pathlib import Path
import sys

import app


def accepted(status, receipt):
    return status == 0 and not receipt.get("product-errors") and bool(receipt.get("success-message"))


def main():
    try:
        receipt = json.loads(Path(os.environ["SIGNING_DIR"], "receipt.json").read_text())
    except ValueError:
        receipt = {}
    ok = accepted(int(sys.argv[1]), receipt)
    report = {
        "sourceSha": os.environ["GITHUB_SHA"], "version": os.environ["APP_VERSION"], "build": os.environ["APP_BUILD_NUMBER"],
        "bundleId": app.BUNDLE_ID, "ipaSha256": hashlib.sha256(app.IPA.read_bytes()).hexdigest(),
        "status": "accepted by App Store Connect" if ok else "not accepted",
        "message": receipt.get("success-message"), "details": receipt.get("details"),
        "errors": [{k: e.get(k) for k in ("code", "message")} for e in receipt.get("product-errors", [])],
    }
    (app.IPA.parent / "delivery.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))
    with open(os.environ.get("GITHUB_STEP_SUMMARY", os.devnull), "a", encoding="utf-8") as summary:
        summary.write(f"## Good Draw {report['version']} ({report['build']})\n{report['status']}. Apple still has to process it. Nothing was submitted for review or released.\n")
    app.require(ok, "App Store Connect did not accept the upload.")


if __name__ == "__main__":
    main()
