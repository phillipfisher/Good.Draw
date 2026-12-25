# Status — 2026-12-24

The game is implemented: all five creative modes, the gallery and all starter art work on an Android emulator and, as far as automation could check, on Windows. It is **not release-ready**. No physical device, iOS device or signed build has been tested, and several gates below need the owner.

| Phase | State |
|---|---|
| 0 Packages and portable foundation | Done |
| 1–4 Engine, saves, all modes, all art | Done |
| 5 Family, rewards, lifecycle | Done where it can be tested without signed builds |
| 6 Validation | Emulator, Windows automation and portable tests done; device matrix open |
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
| `dotnet build src/Good.Draw.App -f net11.0-ios -c Debug` on Windows | code compiles; never linked, installed or run |

## Acceptance results
**Portable (E01–E14, S01–S08, S10–S12, C01–C03, C05, C06, R01–R03):** covered by the automated tests above. The memory test failed once when it shared the process with other tests. It now runs alone and has passed since.

**Android emulator** (API 35, x64, standalone player; phone, landscape and unfolded tablet sizes), observed on screen:
- All six destinations, drawing, fill, stay in the lines, lessons and tracing, mirror patterns, stickers, undo, colors, Little Hands, dark mode, 200% text.
- Pinch zoom; a stroke in progress disappears when the second finger lands and leaves no mark.
- A stroke survives Home, process kill and reopen.
- Rename, duplicate, Trash, restore, delete forever, and PNG export through the system picker (1536×1536, no metadata), including cancel.
- First Splash is earned, equipped and shown on the badge.
- The merged manifest asks only for the Good Family permission and the app's own internal receiver permission. No internet permission.

**Windows** (unpackaged, isolated family store), driven through UI Automation and checked against the saved files:
- Four players with separate art; wrong and right PIN; a blocked player cannot be chosen and gets no folder.
- Time running out and a block during a drawing both save the last change, then return to the picker.
- A failed write shows "not saved yet" with Try again. If the session ends while writing fails, play stays blocked and Try again saves the art.
- 102 drawings with one damaged file: the other 101 work, the damaged one is explained and its file is kept.
- A first launch against the default store moved an earlier store's drawings to the new player without losing any.

**Measured** on the emulator with software graphics, so not evidence for real devices: cold start 1.1–1.6 s; 60 fast crayon strokes: median frame 32 ms, 95th percentile 65 ms, 35% janky; 330 MB total memory.

## Not tested
- Any physical phone, tablet or stylus; anything on iOS or iPadOS.
- How Windows looks, and real mouse, touch and keyboard drawing there: the computer was locked, so only automation worked.
- TalkBack, VoiceOver and Narrator by ear. Names, states and non-drawing alternatives exist and were read through automation.
- Android older than API 35, adoption after installing Good Family, and signed play next to another Good game.
- Long sessions by real toddlers and adults; frame rate on real hardware.

## Known limits
- Status bar icons are white on the light reward and frame pages. Those pages belong to Good.Frame.
- A hard process kill can lose at most the last few seconds, as designed (save after 2 s idle, or every 10 s).

## Owner gates
1. Add `good-draw` to the Good.Frame roster (exact entry in [FAMILY.md](FAMILY.md)). Until then Good Family cannot list the game.
2. Choose and register the shipping app IDs. Builds use `com.phillipfisher.gooddraw.dev`.
3. Approve the candidate icon. Builds show a temporary icon marked DEV.
4. iOS team, App Group and provisioning; the shared Android signing key.
5. Privacy and support pages, store forms and children's policy review.
