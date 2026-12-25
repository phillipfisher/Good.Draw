# Status — 2026-12-25

The game is implemented: all five creative modes, the gallery and all starter art work on an Android emulator, on an iPad simulator and, as far as automation could check, on Windows. It is **not release-ready**. No physical device or signed build has been tested, and several gates below need the owner.

| Phase | State |
|---|---|
| 0 Packages and portable foundation | Done |
| 1–4 Engine, saves, all modes, all art | Done |
| 5 Family, rewards, lifecycle | Done where it can be tested without signed builds |
| 6 Validation | Android emulator, iPad simulator, Windows automation and portable tests done; device matrix open |
| Public release | Not authorized |

## Commands run
Windows 11, SDK 11.0.101, MAUI 11.0.20, SkiaSharp 4.159.0. References as pinned in [REFERENCES.md](REFERENCES.md).

| Command | Result |
|---|---|
| `dotnet test --solution Good.Draw.slnx -c Release` | 107 passed |
| `dotnet run -c Release --project eng/Good.Draw.Authoring -- check` | valid: 24 coloring, 12 lessons, 40 stickers, 8 scenes + blank, 7 patterns, 3 frames, 6 mode cards; 9507 KiB |
| The same tests and check on GitHub (Ubuntu, `eeac74a`) | passed |
| `dotnet build src/Good.Draw.App -f net11.0-android -c Release -p:RuntimeIdentifier=android-x64` | succeeds, 30 MB APK, debug key |
| `dotnet build src/Good.Draw.App -f net11.0-windows10.0.19041.0 -r win-x64` (Debug and Release) | succeeds |
| `dotnet build src/Good.Draw.App -f net11.0-ios -c Debug` on Windows | code compiles |
| Screenshot Maker, iPad Pro 13-inch simulator ([run 51730800742](https://github.com/phillipfisher/Good.Draw/actions/runs/51730800742), `f635b6d`) | Release build ran; all 229 content files match the catalog; 9 of 9 screens captured |
| The same run, iPhone simulator | 6 screens captured, then stopped by a fault in the capture script (the next run, 51739010403, stopped there on both devices, again because of the script); Stamps & Stickers, gallery and settings not yet seen on iPhone |
| App Store metadata, read-only preview ([run 51713895871](https://github.com/phillipfisher/Good.Draw/actions/runs/51713895871)) | matches app 6851860094, draft 1.0; nothing changed at Apple |
| iOS TestFlight workflow | set up, never run |

## Acceptance results
**Portable (E01–E14, S01–S08, S10–S12, C01–C03, C05, C06, R01–R03):** covered by the automated tests above. The memory test failed once when it shared the process with other tests. It now runs alone and has passed since.

**Android emulator** (API 35, x64, standalone player; phone, landscape and unfolded tablet sizes), observed on screen:
- All six destinations, drawing, fill, stay in the lines, lessons and tracing, mirror patterns, stickers, undo, colors, Little Hands, dark mode, 200% text.
- Pinch zoom; a stroke in progress disappears when the second finger lands and leaves no mark.
- A stroke survives Home, process kill and reopen.
- Rename, duplicate, Trash, restore, delete forever, and PNG export through the system picker (1536×1536, no metadata), including cancel.
- First Splash is earned, equipped and shown on the badge.
- The merged manifest asks only for the Good Family permission and the app's own internal receiver permission. No internet permission.

**iOS simulators** (Release build, standalone player, driven by Appium; images looked at one by one):
- iPad: all six destinations, fill, stay in the lines, tracing, a mirror pattern, the sticker picker, saving, the First Splash reward, gallery and settings.
- iPhone: menu, Free Draw, coloring, a lesson, a mirror pattern and the reward.
- The first runs found a real fault: the iOS Release build rewrote the bundled PNGs, so coloring pages and stickers failed their checksum. `OptimizePNGs` is now off, and the build stops if any bundled file differs from the catalog.

**Sticker picker** (replaces the colors while Sticker is selected): Android emulator in phone and tablet sizes, including unfolding, and the iPad simulator. Not seen on iPhone or Windows.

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
- On the iOS simulator, quick strokes lost points near their start, so curves came out flattened. Likely cause, not yet confirmed: iOS combines several finger positions into one event when the app is busy, and only the last one is used. Drawing more slowly in the capture script reduced this but did not remove it on the iPad.
- Fill stops at the soft edge of a line, as specified (color distance 12), which leaves a faint light seam beside strokes of the same color.
- Status bar icons are white on the light reward and frame pages. Those pages belong to Good.Frame.
- A hard process kill can lose at most the last few seconds, as designed (save after 2 s idle, or every 10 s).

## Owner gates
1. Good.Frame lists `good-draw` since roster revision 2. This game still uses the tested preview.1 packages; moving to preview.2 is a separate step.
2. Register the Android and Windows app IDs. Those builds use `com.phillipfisher.gooddraw.dev`. iOS uses the registered `com.phillipfisher.gooddraw`.
3. The shared Android signing key.
4. Privacy and support pages, store forms and children's policy review.
