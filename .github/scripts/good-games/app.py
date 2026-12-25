"""What identifies this app at Apple."""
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
