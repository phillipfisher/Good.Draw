"""Play the real app on a new simulator and photograph it. Everything shown is drawn here by touch."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import time
import urllib.error
import urllib.request

from PIL import Image

import app
from app_store_images import SIZES
import store_image

OUT, DEVICE = Path(os.environ["CAPTURE_DIR"]), os.environ["CAPTURE_DEVICE"]
SIZE = SIZES[{"iphone": "iphone", "ipad-13": "ipad"}[DEVICE]]
# Models whose screen has exactly the size the store set needs.
MODELS = {"iphone": ("iPhone 18 Pro Max", "iPhone 17 Pro Max", "iPhone 16 Pro Max"), "ipad-13": ("iPad Air 13-inch (M4)", "iPad Air 13-inch (M3)", "iPad Air 13-inch (M2)")}[DEVICE]
SERVER = "http://127.0.0.1:4723"
ELEMENT = "element-6066-11e4-a52e-4f735466cecf"
# Screens in the order they are reached. Those with a headline also become store images.
HEADLINES = {
    "01-menu": "A little art studio for everyone",
    "02-free-draw": "Draw whatever you imagine",
    "03-coloring": "Color your own way",
    "04-lesson": "Learn one step at a time",
    "05-mirror": "Make magical patterns",
    "06-stickers": "Build a scene with stickers",
    "07-gallery": "Keep every creation",
}
SCREENS = [*HEADLINES, "08-frame", "09-settings"]
session = None


def simctl(*args, **options):
    return subprocess.run(["xcrun", "simctl", *args], check=True, capture_output=True, text=True, timeout=600, **options).stdout.strip()


def call(method, path, body=None, timeout=180):
    request = urllib.request.Request(SERVER + path, method=method, data=json.dumps(body).encode() if body is not None else None, headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            return json.load(response)["value"]
    except urllib.error.HTTPError as error:
        raise RuntimeError(error.read().decode()[:600]) from None


def wd(method, path, body=None):
    return call(method, f"/session/{session}{path}", body)


def script(name, **arguments):
    return wd("POST", "/execute/sync", {"script": "mobile: " + name, "args": [arguments]})


def find(key, timeout=20, visible=True):
    """An element by automation ID, or by its spoken name."""
    text = json.dumps(key)
    query = f"(name == {text} OR label == {text})" + (" AND visible == 1" if visible else "")
    deadline = time.monotonic() + timeout
    while True:
        found = wd("POST", "/elements", {"using": "-ios predicate string", "value": query})
        if found:
            return found[0][ELEMENT]
        if time.monotonic() > deadline:
            raise RuntimeError(f"Not on screen: {key}")
        time.sleep(.3)


def rect(element):
    r = wd("GET", f"/element/{element}/rect")
    return r["x"], r["y"], r["width"], r["height"]


def scroll_menu(key):
    """The menu is longer than the screen, and a card that is only partly visible cannot be tapped in its middle."""
    height = wd("GET", "/window/rect")["height"]
    for _ in range(6):
        x, y, w, h = rect(find(key, visible=False))
        if 50 < y + h / 2 < height * .85:
            return
        start, end = (.7, .4) if y + h / 2 > height / 2 else (.4, .7)
        script("dragFromToForDuration", duration=.1, fromX=8, fromY=height * start, toX=8, toY=height * end)
        time.sleep(1)
    raise RuntimeError(f"Could not scroll to {key}")


def scroll_sheet(key):
    """The same for the sticker sheet, whose last row can be cut off at the bottom. The drag runs in the gap between two cards, inside the scrolling part."""
    height = wd("GET", "/window/rect")["height"]
    left = rect(find("one-color"))[0]
    for _ in range(4):
        x, y, w, h = rect(find(key, visible=False))
        if y + h / 2 < height * .9:
            return
        gap = x - 5 if x > left + 20 else x + w + 5
        script("dragFromToForDuration", duration=.1, fromX=gap, fromY=height * .85, toX=gap, toY=height * .7)
        time.sleep(1)
        if abs(rect(find(key, visible=False))[1] - y) < 1:
            return  # Nothing left to scroll: on a large screen the whole sheet fits.


def tap(key, timeout=20):
    if key.startswith("mode-") or key == "settings":
        scroll_menu(key)
    if key.startswith("sticker-"):
        scroll_sheet(key)
    try:
        element = find(key, 4)
    except RuntimeError:
        element = find(key, timeout, visible=False)
        script("scrollToElement", elementId=element)
    x, y, w, h = rect(element)
    script("tap", x=x + w / 2, y=y + h / 2)
    time.sleep(.7)


def color(name):
    tap("all-colors")
    tap("sheet-" + name)


def paper():
    """Where the square paper is on screen. It is centered in the canvas with a margin of 8."""
    x, y, w, h = rect(find("canvas"))
    side = min(w, h) - 16
    return x + (w - side) / 2, y + (h - side) / 2, side


def touch(points, milliseconds=45, rest=200):
    """One finger along points given as fractions of the paper. It rests a moment first, because a slow runner can miss the start of a quick stroke."""
    left, top, side = paper()
    move = [{"type": "pointerMove", "duration": 0 if i == 0 else milliseconds, "x": round(left + x * side), "y": round(top + y * side)} for i, (x, y) in enumerate(points)]
    wd("POST", "/actions", {"actions": [{"type": "pointer", "id": "finger", "parameters": {"pointerType": "touch"},
                                        "actions": [move[0], {"type": "pointerDown", "button": 0}, {"type": "pause", "duration": rest}, *move[1:], {"type": "pointerUp", "button": 0}]}]})
    time.sleep(.4)


def dot(x, y):
    left, top, side = paper()
    script("tap", x=left + x * side, y=top + y * side)
    time.sleep(.5)


def arc(cx, cy, radius, start, end, squash=1.0, steps=28):
    angles = [math.radians(start + (end - start) * i / steps) for i in range(steps + 1)]
    return [(cx + radius * math.cos(a), cy + radius * squash * math.sin(a)) for a in angles]


def finer(points, steps=6):
    """More points along the same straight lines, so corners stay sharp."""
    return [(x + (u - x) * i / steps, y + (v - y) * i / steps) for (x, y), (u, v) in zip(points, points[1:]) for i in range(steps)] + points[-1:]


def saved():
    """Wait for the autosave, which also proves that the drawing arrived."""
    deadline = time.monotonic() + 25
    while time.monotonic() < deadline:
        if wd("GET", f"/element/{find('status')}/attribute/label") == "Saved":
            return
        time.sleep(.5)
    raise RuntimeError("The drawing was not saved")


class Capture:
    def __init__(self):
        self.done, self.errors, self.files, self.udid, self.model, self.runtime, self.server = [], [], [], None, None, None, None
        (OUT / "raw").mkdir(parents=True, exist_ok=True)
        (OUT / "store").mkdir(exist_ok=True)

    def shoot(self, name, *expected):
        for key in expected:
            find(key)
        time.sleep(.8)
        target = OUT / "raw" / f"{name}.png"
        simctl("io", self.udid, "screenshot", str(target))
        with Image.open(target) as image:
            if image.size != SIZE:
                raise RuntimeError(f"{self.model} gives {image.size}, not {SIZE}")
            if len(image.convert("RGB").resize((60, 120)).getcolors(7200)) < 5:
                raise RuntimeError(f"{name} looks blank")
        self.done.append(name)
        print("Captured", name, flush=True)

    # ---- the tour ----

    def open_mode(self, mode, item=None):
        tap("mode-" + mode)
        if item:
            tap(item)
        find("canvas")
        time.sleep(1)

    def home(self, steps):
        for _ in range(steps):
            tap("back")
        find("mode-free-draw", visible=False)

    def tour(self):
        find("mode-free-draw", 90)
        self.shoot("01-menu", "settings", "mode-coloring-book")

        self.open_mode("free-draw")
        tap("tool-brush")
        tap("size-large")
        color("green")
        touch([(i / 24, .74 - .07 * math.sin(i / 24 * math.pi * 1.6)) for i in range(25)])
        tap("tool-fill")
        dot(.5, .93)
        color("sky")
        dot(.5, .08)
        tap("tool-rainbow")
        touch(arc(.5, .66, .34, 200, 340))
        touch(arc(.5, .66, .27, 200, 340))
        tap("tool-brush")
        color("yellow")
        for radius in (.075, .05, .02):
            touch(arc(.84, .17, radius, 0, 372))
        for x, petals in ((.18, "pink"), (.46, "red"), (.76, "purple")):
            color("green")
            touch([(x, .95), (x + .01, .88), (x, .82)])
            color(petals)
            touch(arc(x, .8, .035, 0, 372, steps=16))
            color("yellow")
            dot(x, .8)
        saved()
        self.shoot("02-free-draw", "undo", "done")
        tap("done")
        self.shoot("08-frame", "First Splash")
        tap("Equip Frame")
        find("canvas")
        self.home(1)

        self.open_mode("coloring-book", "coloring-busy-bee")
        tap("tool-fill")
        for name, spots in (("sky", [(.1, .1)]), ("yellow", [(.36, .55), (.5, .45), (.7, .43)]), ("green", [(.1, .95), (.777, .837)]), ("pink", [(.844, .56), (.943, .61), (.94, .715), (.844, .757), (.75, .715), (.75, .61)]), ("orange", [(.844, .66)])):
            color(name)
            for spot in spots:
                dot(*spot)
        saved()
        self.shoot("03-coloring", "stay-in-lines")
        self.home(2)

        self.open_mode("learn-to-draw", "lesson-sleepy-cat")
        tap("trace")
        touch(arc(.325, .43, .176, 0, 368, squash=.886))
        tap("next-step")
        touch(finer([(.177, .36), (.178, .19), (.275, .265)], 12))
        touch(finer([(.375, .265), (.472, .19), (.475, .36)], 12))
        tap("next-step")
        saved()
        self.shoot("04-lesson", "reference", "next-step")
        self.home(2)

        self.open_mode("mirror-magic", "symmetry-flower-6")
        tap("tool-rainbow")
        tap("size-large")
        touch([(.5 + .02 * math.sin(t / 3) + .24 * t / 24, .45 - .3 * t / 24) for t in range(25)])
        tap("tool-brush")
        color("purple")
        touch(arc(.5, .2, .08, 90, 330))
        color("teal")
        touch(arc(.56, .33, .05, 0, 300, steps=16))
        color("orange")
        touch(arc(.5, .4, .045, 180, 360, steps=12))
        saved()
        self.shoot("05-mirror", "pattern")
        self.home(2)

        self.open_mode("stamps-stickers", "scene-garden")
        for group, sticker, x, y in (("animals", "fox", .3, .66), ("animals", "butterfly", .66, .3), ("animals", "turtle", .7, .74), ("animals", "bee", .4, .4), ("nature", "sunflower", .86, .56), ("nature", "mushroom", .13, .74)):
            tap("choose-sticker")
            tap("stickers-" + group)
            tap("sticker-" + sticker)
            tap("size-large")
            dot(x, y)
        saved()
        self.shoot("06-stickers", "choose-sticker", "place-sticker")
        self.home(2)

        tap("mode-my-gallery")
        self.shoot("07-gallery", "filter-all", "trash")
        self.home(1)

        tap("settings")
        self.shoot("09-settings", "little-hands", "frames")
        self.home(1)

        # Not for the store: quick circles must stay round and closed.
        self.open_mode("free-draw")
        tap("tool-brush")
        for x, y, speed in ((.27, .27, 16), (.73, .27, 10), (.27, .73, 6), (.73, .73, 3)):
            touch(arc(x, y, .18, 0, 365, steps=48), milliseconds=speed, rest=0)
        saved()
        self.shoot("10-quick-strokes", "undo")

    # ---- the simulator ----

    def boot(self):
        runtimes = [r for r in json.loads(simctl("list", "runtimes", "-j"))["runtimes"] if r.get("isAvailable") and ".iOS-" in r["identifier"]]
        runtimes.sort(key=lambda r: tuple(map(int, r["version"].split("."))), reverse=True)
        types = {t["name"]: t["identifier"] for t in json.loads(simctl("list", "devicetypes", "-j"))["devicetypes"]}
        for name in MODELS:
            for runtime in runtimes:
                if name in types and self.udid is None:
                    try:
                        self.udid = simctl("create", "Good Draw Capture", types[name], runtime["identifier"])
                        self.model, self.runtime = name, runtime["version"]
                    except subprocess.CalledProcessError:
                        print(f"{name} does not run iOS {runtime['version']}", flush=True)
        if self.udid is None:
            raise RuntimeError(f"This runner has none of {MODELS}. Runtimes: {[r['version'] for r in runtimes]}. Devices: {sorted(types)}")
        print("Simulator:", self.model, self.runtime, flush=True)
        simctl("boot", self.udid)
        simctl("bootstatus", self.udid, "-b")
        simctl("ui", self.udid, "appearance", "light")
        simctl("status_bar", self.udid, "override", "--time", "9:41", "--dataNetwork", "wifi", "--wifiMode", "active", "--wifiBars", "3", "--batteryState", "charged", "--batteryLevel", "100")
        simctl("install", self.udid, str(app.ROOT / "src/Good.Draw.App/bin/Release/net11.0-ios/iossimulator-arm64/Good.Draw.App.app"))

    def connect(self):
        global session
        self.server = subprocess.Popen(["appium", "--address", "127.0.0.1", "--port", "4723"], stdout=(OUT / "appium.log").open("w"), stderr=subprocess.STDOUT)
        deadline = time.monotonic() + 300  # The first start on a busy runner can take minutes.
        while True:
            try:
                call("GET", "/status", timeout=5)
                break
            except OSError:
                if self.server.poll() is not None or time.monotonic() > deadline:
                    raise RuntimeError("Appium did not start; see appium.log") from None
                time.sleep(1)
        wanted = {"platformName": "iOS", "appium:automationName": "XCUITest", "appium:udid": self.udid, "appium:bundleId": app.BUNDLE_ID, "appium:noReset": True,
                  "appium:platformVersion": self.runtime, "appium:deviceName": self.model, "appium:isHeadless": True, "appium:orientation": "PORTRAIT",
                  "appium:language": "en", "appium:locale": "en_US", "appium:skipSyncUiDialogTranslation": True, "appium:newCommandTimeout": 300,
                  "appium:wdaLaunchTimeout": 300000, "appium:wdaConnectionTimeout": 180000, "appium:waitForIdleTimeout": 1}
        for attempt in range(3):
            try:
                session = call("POST", "/session", {"capabilities": {"alwaysMatch": wanted, "firstMatch": [{}]}}, timeout=900)["sessionId"]
                return
            except (OSError, RuntimeError) as error:
                print(f"::warning::Appium session {attempt + 1} failed: {error}", flush=True)
        raise RuntimeError("Appium did not start a session")

    def diagnose(self):
        for action in (lambda: simctl("io", self.udid, "screenshot", str(OUT / "failure.png")), lambda: (OUT / "failure.xml").write_text(wd("GET", "/source"))):
            try:
                action()
            except Exception as error:
                print("No diagnostics:", error, flush=True)

    def close(self):
        if session:
            try:
                call("DELETE", f"/session/{session}", timeout=30)
            except (OSError, RuntimeError):
                pass
        if self.server:
            self.server.terminate()
        if self.udid:
            subprocess.run(["xcrun", "simctl", "shutdown", self.udid], check=False)
            subprocess.run(["xcrun", "simctl", "delete", self.udid], check=False)

    def report(self):
        for folder in ("raw", "store"):
            for file in sorted((OUT / folder).glob("*.png")):
                with Image.open(file) as image:
                    self.files.append({"screen": file.stem, "path": f"{folder}/{file.name}", "width": image.width, "height": image.height, "sha256": hashlib.sha256(file.read_bytes()).hexdigest()})
        (OUT / "capture.json").write_text(json.dumps({
            "device": {"iphone": "iphone", "ipad-13": "ipad"}[DEVICE], "model": self.model, "runtime": self.runtime, "orientation": "portrait", "locale": "en-US",
            "sourceSha": os.environ.get("GITHUB_SHA"), "version": app.source_version(), "errors": self.errors, "files": self.files}, indent=2) + "\n")

    def run(self):
        try:
            self.boot()
            self.connect()
            self.tour()
            missing = set(SCREENS) - set(self.done)
            if missing:
                raise RuntimeError(f"Missing screens: {sorted(missing)}")
            for name, headline in HEADLINES.items():
                store_image.render(OUT / "raw" / f"{name}.png", headline, OUT / "store" / f"{name}.png")
        except Exception as error:
            detail = f"{error} {getattr(error, 'stderr', '') or ''}".strip()
            self.errors.append(detail)
            print(f"::error::{detail}", flush=True)
            self.diagnose()
        finally:
            self.close()
            self.report()
        if self.errors:
            raise SystemExit(1)


if __name__ == "__main__":
    Capture().run()
