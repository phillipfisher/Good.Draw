# Implementation plan for Claude Code

All phases below are future work. Do not report the handoff as app development. User asked for design-only now; this file directs the later implementation assignment. Produce a complete production-intent game, not six unrelated PoCs. Keep scope deliberately simple and finish unblocked work before asking about external gates.

## Phase 0 — reference and build foundation
- Inspect working tree; read every linked handoff and current pinned upstream standards. Record versions/SHA and discrepancies in STATUS.md. Obtain reviewed exact Good.Frame/Family preview packages from official upstream CI artifact or build locally; verify package hashes. Determine actual build runner SDK/workloads and compatible Skia. Keep portable solution independently buildable. Plan app IDs from verified registration (dev-only ID for local validation if needed, never shipping guess).
- Initialize .slnx, project structure, central packages, CI for portable tests and content checks (no signing secrets). Conditional Android/iOS/Windows jobs where workloads/runners available. Add documentation for reproducible commands, app project build and local feed.
- If Good.Frame catalog entry absent, flag precise separate upstream registration gate; use real reserved ID in integration tests, don't edit upstream. Reference-only icon until owner-approved production adoption; temporary development icon may be clearly labeled and not submitted. Preserve existing AGPL license. No app registration, store metadata upload or signing modifications.

## Phase 1 — one excellent blank canvas vertical slice
- Implement core input state, aspect-fit viewport, touch/mouse/stylus and pinch/pan, brush/eraser/palette/size, undo/redo dirty tiles, clear, paper choice and export compositing. Test coordinate conversions across aspect, zoom, rotations; no ghost mark after cancellation. Verify deterministic rendering and one action per gesture.
- Implement native private per-profile storage/archive format, atomic save/recovery, gallery-derived metadata, save queues, no blank gallery pollution. Add failure injection and corrupted/newer fixture tests.
- Wire actual Good.Frame app shell and host callbacks, main menu with real player badge, navigation, editor and first gallery card. Use real shared policy not fake fallback. Use test-only portable harness if app blocked by packages; no shipping path that bypasses.
- Gate: visible playable Free Draw, save/reopen pixel match, undo/reset, rotation and app background on at least one available target; all portable tests green, document other targets not tested.

## Phase 2 — common canvas polish and palette
- Add Crayon, Marker, Pencil, Rainbow, Fill, custom colors/recents, palette/More sheet, Little Hands, accessible controls, theme/resources, left/right rail and hand navigation. Validate contrast and largest labels. Measure brush latency/memory on available targets.
- Finish Gallery (continue, open/rename/duplicate/finish, filters, Trash/recovery/permanent delete, full-resolution export using OS actions). Exercise each with interrupted writes/storage failure. No image import/online features.
- Gate: no inaccessible toolbar under smallest landscape/portrait, all tools visually distinct and actual, no placebo controls.

## Phase 3 — Coloring Book and Learn to Draw
- Codify runtime content schemas, original examples, validation/authoring export pipeline, actual bundles. First a line-art page and lesson end-to-end, then all 24 coloring pages and 12 lessons per recipe. Region maps deterministic, named accessible fill, stay-inside clipping, intact line art; lessons cumulative references/trace, next/previous never rewrites drawing, guides excluded from export.
- Validate every asset dimensions/IDs/regions/steps and render contact sheets, inspect previews and all lesson step changes. Do not count authoring recipes as actual assets.
- Gate: every page and lesson usable offline, reopen exact mode metadata, undo/fill, guide export exclusion, zero invalid/missing region/lesson assets.

## Phase 4 — Mirror Magic and Stamps & Stickers
- Build all 7 validated symmetry transform sets, per-gesture union coverage, symmetric eraser and stamp orientation, guide excluded from save/export. Build 40 original stickers/alpha stamp variants and 8 original scenes plus blank. Scene immutable, preview touch-up placement, size/rotation and accessible grid alternative. Integrate stickers into other modes as specified.
- Gate: mirror transform numerical and pixel tests (center/axis intersections, polygon orientation and clipping), sticker gesture cancel, same art after reopen, previews correspond to actual content; all content counts validated, no placeholders.

## Phase 5 — Family, rewards, lifecycle and platform polish
- Implement durable receipt reconciliation, 3 original frames, Good.Frame reward/selector/gallery, equipped frame in picker and menu. No auto-equip, no reward loops. Exercise synthetic profiles, block/PIN/limits, time warning + expiration during real drawing/fill/export, save failure, switch, archive/remove/restore, standalone migration and conflicts, shared-store failures. Use real packages/device apps for interop.
- Validate iOS App Group with owner-approved entitlement, Android signing compatibility and Windows unpackaged default store; no signing edits or device upload unless authorized. If signed tests unavailable, record exact gap. Confirm roster entry/refresh remains external gate.
- Complete native accessibility, text scaling and orientation, dark/light, all screen sizes, low-memory/disk, airplane mode, no network (capture/test). Review original art and privacy manifest/permissions. Launch remains silent and doesn't affect background audio. Store actual screenshots only once real app exists.
- Gate: all six destinations, no stubs, reliable per-profile saves and recovery, actual automated test pass and applicable platform/device evidence.

## Phase 6 — validation/report (not submission)
- Run all portable, content and platform checks. Test installation and real gameplay on available devices; document actual commands, versions, SHA, outputs and device matrix. Record limits/failures; correct unintended defects, no fabricated passes.
- Review Good.Games release checklist and RELEASE.md. Prepare draft listing/privacy, actual screenshots if available, source provenance, update STATUS.md. Report external gates for registered IDs, roster, icon approval, signed testing and store/legal review. Never mark released or submit/publish without separate approval.
- Main branch: small coherent commits after validated phase; no force push or PR in this repo unless requested. If concurrent work appears, stop/reconcile before modifying. Do not push reference or companion repos.

## Completion definition

“Implementation complete” means all specified game destinations and content exist and function, unit/integration/content tests run, real layouts checked on available target(s), failures listed and addressed, durable art recovery and policy enforcement verified where possible, no placeholders. “Release-ready” additionally requires production signing, device/accessibility/store validation, catalog and approved artwork, and explicit owner approval. Neither means published.
