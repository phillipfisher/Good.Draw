# Verification matrix (future implementation)

All rows initially **Not run**. Use xUnit v3 and deterministic seeded fixtures, content validation, integration tests with real client, and actual platform/manual checks. Report pass/fail/not run, command, commit/SDK, target/device, log or screenshot evidence. Do not substitute screenshots, static specs or mock data for implemented behavior.

## Automated portable and rendering

| ID | Scenario | Expected |
|---|---|---|
| E01 | Fit tall/wide/square art into phone/tablet/desktop, density scaling | Correct aspect and inverse mapping; no phantom mark outside paper. |
| E02 | Tap, quick diagonal, curves, edge crossing, sparse events | Dot or continuous smooth stroke, bounds clipped, endpoints preserved; sample rate doesn't change width/opacity. |
| E03 | Pinch during preview, two-pointer release, cancel, wheel/hand pan | Preview canceled, viewport only, no ghost mark after lift; fit resets transform. |
| E04 | Brush, crayon, pencil, marker, rainbow | Expected widths, deterministic pixels given seed, marker union coverage, distance-driven rainbow not time-based. |
| E05 | Eraser on paper/scene/color page | Clears only paint alpha, never edits base/ink, transparent pixels correct; white paint distinct. |
| E06 | Undo/redo each tool/sticker/fill/clear/paper | Pixel-exact before/after; one gesture one action; no-op not counted; branching clears redo; 50/48 MiB bounded, clear undoable. |
| E07 | Free fill adjacent colors, barriers, diagonal corner, transparent area, large canvas | Frozen seed comparison, four neighbors, no unintended leaks, bounded allocation; cancel leaves original. |
| E08 | Coloring fill and region clip | Every selected region only; recolor overrides paint there; ink intact; off permits free marks under ink; invalid region tap no-op; named label action equivalent. |
| E09 | Lessons next/previous, trace on/off, arbitrary order | Paint unchanged, bounded step metadata, guide invisible in art/thumb/export. |
| E10 | Each mirror mode (2/4/6/8 transforms), center, corners | Correct canonical transforms and mapped orientation; symmetrical color/texture, no doubled opacity, axis/center de-duplication, one undo. |
| E11 | Sticker placement, sizes, rotation, cancel, edge, symmetrical variant, clip | Preview only until release, correct orientation/size/anchor, no hidden object state; eraser/undo exact. |
| E12 | Palette/theme/Little Hands toggles | Settings scoped per player; no art alteration, selected tool/size/recents safe, no hue dependency for Rainbow/Eraser. |
| E13 | Invalid NaN/infinite/huge sample, stale worker result | Correct reject/clamp, no resource blowup or stale write to different project. |
| E14 | 1000 actions incl. clear/undo, repeated editor entry/exit | History/cache bounds, disposal, latest artwork preserved, not quadratic memory growth. |

## Persistence and security

| ID | Scenario | Expected |
|---|---|---|
| S01 | New blank open/back vs first real mark or explicit Done | Blank visit no file; intentional art/Done saved; reward eligibility separately checked. |
| S02 | Autosave quiet 2s / continuous completed edits 10s | Correct latest revision persisted, no partial preview, no older async write after newer. |
| S03 | Reopen all five creative modes | Pixel-exact art and mode settings, correct source embeds after simulated catalog change, history reset documented. |
| S04 | Failure during temp write/backup/rename/flush (disk full, access denied, cancel) | Primary/prev recoverable, dirty state retained, user retry, no silent reset. |
| S05 | Corrupt hash/PNG/JSON/thumbnail, unknown schema/enum, oversized zip/path traversal/duplicate entries/zip bomb | Safe bounded rejection, preserve files, recovery placeholder, validate before allocation; unrelated gallery works. |
| S06 | Crash after new artifact primary but before profile receipt/last pointer | Reconcile once after load, correct frame count; no phantom/double reward. |
| S07 | Rename Unicode/control/path chars, duplicate, finish, modify after finished | Valid title, safe filename; copy new ID with duplicate provenance, finished receipt immutable; editing doesn't farm rewards. |
| S08 | Trash move interrupted, restore conflicting ID, delete forever | Preserve both recoverable copies on conflict; explicit only; no automatic expiry or cross-profile deletion. |
| S09 | Export each mode, cancel OS picker, extra art modifications | Exact full-resolution composite, no guides/PII, correct metadata/safe name, current file intact, temp cleanup. |
| S10 | Profile A/B same titles, concurrent save, re-open and switch | Files keyed by GUID, no stale canvas/thumb/preview, no cross-player leakage, no folder creation by picker read. |
| S11 | Older/newer format and simulated migration | Show meaningful error, original preserved, validated atomic migration only; no data loss. |
| S12 | Disk storage usage and Trash | Per player only, no auto eviction, bounds per archive not per collection. |

## Content and reward validation

| ID | Required |
|---|---|
| C01 | Runtime catalog and all type schemas valid; all hashes/sizes/media match; no duplicate paths/ref gaps or runtime URL. |
| C02 | 24 actual coloring pages: 8 each tier; valid region IDs/labels, background, anti-alias/region correspondence, test-colored contact sheets with no leaks. Every page checked visually at full and small size. |
| C03 | 12 actual lessons (4/tier), 3–7 valid cumulative stages, each image matches instruction, preview final matches. Check all step changes. |
| C04 | 40 original stickers, 8 each category, declared tint variants, alpha correctness at all sizes, 8 scenes + blank, 2 sticker compositions/scene inspected. |
| C05 | 7 generated symmetry previews match transforms, 3 original transparent avatar frames legible at 56 px, 6 original mode icons, provenance and rights recorded. No placeholder/missing/doubled artwork. |
| C06 | No essential online requests, remote URLs, protected art, mature/dangerous content, brand imitation, photos or real family data. Offline catalog fully functional. |
| R01 | First meaningful original Done earns First Splash once; pristine, duplicate, repeated Done/undo/rename don't earn extra. |
| R02 | Three distinct eligible modes earn Curious Creator once; 10 distinct eligible originals earn Rainbow Studio once. No auto-equip, no teaser locks, equip/none/later persisted. |
| R03 | Crash between finish and profile save; interrupted notification; trash and delete; migrate profile. Durable deduped earned/equipped state, no duplicate prompt, no lost frame. |

## Actual app / Good Family integration

| ID | Scenario | Expected |
|---|---|---|
| F01 | First launch with no active profile; eligible remembered profile; startup picker preference | Actual shell follows authoritative Family behavior; no second Player or custom auth. |
| F02 | Shared profiles across Good Draw + Good Family + another signed game | Same IDs/avatars, independent artwork/frame, no Family art access. |
| F03 | Profile PIN incorrect/correct, autolock, block/time exhaustion, all blocked | Actual client semantics, no bypass, no composing/loading artwork before authorization. |
| F04 | Time warning + expiry during brush, fill, sticker, save, modal/export | Freeze input promptly; finalize pending stroke as specified, no partial fill/stamp, save durably, exit picker. |
| F05 | Background/resume/OS close during drawing, 2-second quiet checkpoint, orientation | Latest completed/settled artwork restored, no stale events after resume, Family counts foreground only. |
| F06 | Save failure during policy close | Client save-failed state, blocked input, retry retains artwork, no new profile/session bypass. |
| F07 | Valid Family PIN extension, blocked/profile PIN precedence | Actual shared flow and scopes, never treats family PIN as profile unlock or permanent change. |
| F08 | Android app absent, install central, migrate conflict, uninstall/reinstall, restore | True standalone via package, idempotent adoption, target/source kept, exact GUID reconnect, installed-but-failing store never silently standalone. |
| F09 | Archive/delete active profile, restore same ID | Safe save/stop; other player sees no art; only recovered same ID reconnects. |
| F10 | iOS App Group provisioning/signing and cross-app devices; Windows unpackaged default store; Android shared key | Actual signed app behavior and error paths, no mock proof. |
| F11 | Catalog entry and Good Family refresh using current roster | Stable good-draw planned ID present and restrictable, no fake release/links; offline snapshot/cache behavior from actual client. Pending separate authorization as of handoff. |

## Manual device/playability matrix

At minimum: smallest supported iPhone class (iOS 15+ where available), current iPhone portrait/landscape, iPad portrait/landscape, Android small phone API 26+ plus current phone/tablet, Windows 10/11 unpackaged mouse/keyboard/resizable window. Record actual device/OS, build/version, signing, orientation, resolution, touch/stylus/pointer, status. Test actual physical where possible; emulator/simulator is explicitly labeled and not a replacement for signed interop.

- Toddler usability (adult observation, no child personal data): from permitted launch, choose mode by picture, mark, change color, undo, Done/back without instructions; large Little Hands controls reachable and accidental double action harmless. Standard layout likewise simple.
- Adult usability: 15–30 min detailed coloring, mirror pattern, drawing lesson, scene; no pro-tool friction, no forced completion, no ad/monetization. Use all modes, 1000 strokes and 100 gallery items; no UI stalls or memory leak; record median/p95 input latency, fill, save latency, FPS, memory and startup with device/method. Stress rapid strokes, repeated large clear/fill, zoom.
- Native accessibility: VoiceOver, TalkBack, Narrator; traverse main/menu/toolbar, palette states, hints and labels, named color region fill and sticker position controls, focus, keyboard undo and no trapped focus. Test high contrast and largest system text, dark/light, reduced motion, controls not clipped at small landscape. Record spatial canvas limitations and mitigations; no certification claim.
- Offline from first launch through all features on eligible profile (and documented shared-store absent state), no requests/permissions from game, OS links/export intentional. Background music/podcast continues because app emits no audio. Airplane mode gallery save/reopen, no empty online-only art.
- Gallery/share/Trash real OS; clean export PNG and cancellation; no permissions beyond scoped picker. Storage full/low-memory/process kill, update/relaunch. Compare old vs new save pixels and metadata, never reset identity.
- Family limit while drawing and modal, switch between profiles with PINs, block and grant, signed interoperability including Android migration and entitlement errors. Test status reported to Good Family after catalog registration only.
- Actual screenshots: capture launch/menu, five editors with genuine art, gallery, settings, phone/tablet/landscape before store marketing. All previews/current states accurate. Do not present reference SVGs as screenshots.

## Suggested CI

Portable xUnit invocation per pinned SDK using Microsoft.Testing.Platform (e.g. `dotnet test --solution Good.Draw.slnx` if solution excludes app workloads; verify actual runner CLI). Run authored content validator with actual command and all negative fixtures. Build app separately against actual installed MAUI workload per target, use no store credentials; iOS simulator/macOS runner, Android emulator, Windows unpackaged runner; only claim checks actually executed. Document precise commands in STATUS.md. Don't silently skip workload or device tests and call them passed.
