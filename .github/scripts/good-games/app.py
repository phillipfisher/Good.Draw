"""What identifies this app at Apple."""
import hashlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
BUNDLE_ID = "com.phillipfisher.gooddraw"
TEAM_ID = "567HC2Y925"
APP_GROUP = "group.com.phillipfisher.goodgames"
IPA = ROOT / "artifacts/ios/GoodDraw.ipa"


def require(ok, reason):
    if not ok:
        raise SystemExit(f"::error::{reason}")


def source_version():
    """The marketing version in the app project, after checking that its iOS bundle ID is the registered one."""
    project = ET.parse(ROOT / "src/Good.Draw.App/Good.Draw.App.csproj").getroot()
    ids = [e.text for e in project.iterfind("./PropertyGroup/ApplicationId") if not e.get("Condition")]
    require(ids == [BUNDLE_ID], "The project's iOS bundle ID is not the registered one.")
    version = project.findtext("./PropertyGroup/ApplicationDisplayVersion") or ""
    require(re.fullmatch(r"\d+(\.\d+){1,2}", version), "ApplicationDisplayVersion must be two or three numbers.")
    return version


def verify_content(read):
    """Every bundled art file must still match the catalog, or the app refuses to open it. `read` takes a path in the app bundle."""
    files = [f for entry in json.loads(read("content/catalog.json"))["entries"] for f in entry["files"].values()]
    require(files, "The catalog in the app is empty.")
    for file in files:
        try:
            data = read("content/" + file["path"])
        except (KeyError, OSError):
            data = b""
        require(hashlib.sha256(data).hexdigest() == file["sha256"], f"{file['path']} in the app differs from the catalog.")
    print(f"All {len(files)} content files in the app match the catalog.")


if __name__ == "__main__":
    import sys
    verify_content(lambda path: (Path(sys.argv[1]) / path).read_bytes())
