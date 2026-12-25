# Status — 2026-12-25

The game is implemented: all five creative modes, the gallery and all starter art work on an Android emulator, on iPhone and iPad simulators and, as far as automation could check, on Windows. It is **not release-ready**. Build 1.0 (2.1) is on TestFlight and chosen for review, with the listing and images in place, but nothing was submitted. Nobody has tried it on a physical device yet, and several gates below need the owner.

| Phase | State |
|---|---|
| 0 Packages and portable foundation | Done |
| 1–4 Engine, saves, all modes, all art | Done |
| 5 Family, rewards, lifecycle | Done where it can be tested without signed builds |
| 6 Validation | Android emulator, iPhone and iPad simulators, Windows automation and portable tests done; device matrix open |
| Public release | Not authorized |

## Commands run
Windows 11, SDK 11.0.101, MAUI 11.0.20, SkiaSharp 4.159.0. References as pinned in [REFERENCES.md](REFERENCES.md).

| Command | Result |
|---|---|
| `dotnet test --solution Good.Draw.slnx -c Release` | 109 passed |
| `dotnet run -c Release --project eng/Good.Draw.Authoring -- check` | valid: 24 coloring, 12 lessons, 40 stickers, 8 scenes + blank, 7 patterns, 3 frames, 6 mode cards; 9507 KiB |
| The same tests and check on GitHub (Ubuntu, `eeac74a`) | passed |
| `dotnet build src/Good.Draw.App -f net11.0-android -c Release -p:RuntimeIdentifier=android-x64` | succeeds, 30 MB APK, debug key |
| `dotnet build src/Good.Draw.App -f net11.0-windows10.0.19041.0 -r win-x64` (Debug and Release) | succeeds |
| `dotnet build src/Good.Draw.App -f net11.0-ios -c Debug` on Windows | code compiles |
| Screenshot Maker, iPhone 18 Pro Max and iPad Pro 13-inch simulators ([run 51753253905](https://github.com/phillipfisher/Good.Draw/actions/runs/51753253905), `844a112`) | Release build ran; 10 of 10 screens captured on each; every image looked at |
| App Store metadata, read-only preview ([run 51713895871](https://github.com/phillipfisher/Good.Draw/actions/runs/51713895871)) | matches app 6851860094, draft 1.0; nothing changed at Apple |
| iOS TestFlight ([run 51753309402](https://github.com/phillipfisher/Good.Draw/actions/runs/51753309402), `844a112`) | tests, signing and checks passed; Apple accepted and processed **1.0 (2.1)**. An earlier upload, 1.0 (1.1), lacks these fixes |
| App Store images ([run 51767719197](https://github.com/phillipfisher/Good.Draw/actions/runs/51767719197)) | 7 iPhone and 7 iPad screenshots, header and search results image placed and read back |
| Prepare App Review ([run 51768098709](https://github.com/phillipfisher/Good.Draw/actions/runs/51768098709)) | 1.0 (2.1) chosen for review; nothing submitted |

## Acceptance results
**Portable (E01–E14, S01–S08, S10–S12, C01–C03, C05, C06, R01–R03):** covered by the automated tests above. The memory test failed once when it shared the process with other tests. It now runs alone and has passed since.

**Android emulator** (API 35, x64, standalone player; phone, landscape and unfolded tablet sizes), observed on screen:
- All six destinations, drawing, fill, stay in the lines, lessons and tracing, mirror patterns, stickers, undo, colors, Little Hands, dark mode, 200% text.
- Pinch zoom; a stroke in progress disappears when the second finger lands and leaves no mark.
- A stroke survives Home, process kill and reopen.
- Rename, duplicate, Trash, restore, delete forever, and PNG export through the system picker (1536×1536, no metadata), including cancel.
- **Prevent In-Game Deletes**, with the real Good Family app: Clear, Move to Trash and Delete forever each ask for the Family PIN and then the usual question. A wrong PIN, Back, or no Family PIN leaves the drawing unchanged. An unprotected player only sees the usual question.
- A quick circle stays round and closed, and filling it leaves no seam.
- First Splash is earned, equipped and shown on the badge.
- The merged manifest asks only for the Good Family permission and the app's own internal receiver permission. No internet permission.

**iOS simulators** (Release build, standalone player, driven by Appium; images looked at one by one):
- iPad: all six destinations, fill, stay in the lines, tracing, a mirror pattern, the sticker picker, saving, the First Splash reward, gallery and settings.
- iPhone: the same screens as iPad.
- Quick circles: all four round on iPad. On iPhone the three slower ones (0.3 to 0.8 seconds) are closed without gaps; the fastest (0.14 seconds) lost about 25 ms of movement and has one flat side. The slow simulator is the likely cause, but this is not proven. Try fast scribbles on a real iPhone.
- The first runs found a real fault: the iOS Release build rewrote the bundled PNGs, so coloring pages and stickers failed their checksum. `OptimizePNGs` is now off, and the build stops if any bundled file differs from the catalog.

**Sticker picker** (replaces the colors while Sticker is selected): Android emulator in phone and tablet sizes, including unfolding, and the iPhone and iPad simulators. Not seen on Windows.

**Windows** (unpackaged, isolated family store), driven through UI Automation and checked against the saved files:
- Four players with separate art; wrong and right PIN; a blocked player cannot be chosen and gets no folder.
- Time running out and a block during a drawing both save the last change, then return to the picker.
- A failed write shows "not saved yet" with Try again. If the session ends while writing fails, play stays blocked and Try again saves the art.
- 102 drawings with one damaged file: the other 101 work, the damaged one is explained and its file is kept.
- A first launch against the default store moved an earlier store's drawings to the new player without losing any.

**Measured** on the emulator with software graphics, so not evidence for real devices: cold start 1.1–1.6 s; 60 fast crayon strokes: median frame 32 ms, 95th percentile 65 ms, 35% janky; 330 MB total memory.

## Not tested
- Any physical phone, tablet or stylus, including iPhone and iPad.
- On iOS: rotation, dark mode, large text, export, and being closed in the middle of a drawing.
- How Windows looks, and real mouse, touch and keyboard drawing there: the computer was locked, so only automation worked.
- TalkBack, VoiceOver and Narrator by ear. Names, states and non-drawing alternatives exist and were read through automation.
- Android older than API 35, adoption after installing Good Family, and signed play next to another Good game.
- Long sessions by real toddlers and adults; frame rate on real hardware.

## Known limits
- Status bar icons are white on the light reward and frame pages. Those pages belong to Good.Frame.
- A hard process kill can lose at most the last few seconds, as designed (save after 2 s idle, or every 10 s).

## Owner gates
1. Register the Android and Windows app IDs. Those builds use `com.phillipfisher.gooddraw.dev`. iOS uses the registered `com.phillipfisher.gooddraw`.
2. The shared Android signing key.
3. The remaining App Store answers and the submission, see [LISTING.md](../appstore/LISTING.md), and a children's policy review.
