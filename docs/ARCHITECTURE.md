# Implementation architecture (not implemented)

C# / .NET MAUI / XAML and SkiaSharp. Build small concrete components, not an engine framework. Do not port another game or use a web canvas. Use [REFERENCES.md](REFERENCES.md) to verify dependencies and exact target TFMs.

## Project structure

```text
Good.Draw.slnx                  # portable solution/test entry; separate app build where workloads needed
global.json
Directory.Build.props          # nullable, implicit usings, deterministic
Directory.Packages.props
NuGet.config                   # exact approved local package feed + nuget.org
src/Good.Draw.Core/             # net11.0, immutable model, geometry, input state, mode rules
src/Good.Draw.Rendering/        # net11.0, SkiaSharp raster, masks, brush and thumbnail/export
src/Good.Draw.Storage/          # net11.0, format validation, files, recovery, gallery, rewards
src/Good.Draw.App/              # MAUI, native pages, controls, platform services, Good.Frame host
tests/Good.Draw.Tests/          # xUnit v3 portable tests; native Linux Skia dependency
tests/fixtures/                 # synthetic art, malicious/corrupt/versioned examples
src/Good.Draw.App/Resources/Raw/content/  # actual compiled bundled content
packages/                       # exact reviewed Good.Frame/Family packages if not published
eng/                            # content validator, build scripts, lock manifests
.github/workflows/              # CI checks only, no store deploy
```

Adjust names if justified; keep dependencies acyclic: Core independent; Rendering -> Core; Storage -> Core (+ Rendering only for validated image/thumbnail services if necessary); App -> these and Good.Frame. No gameplay logic inside Family. No unnecessary external DB, async bus, ECS, plugin architecture, server, network content, physics or custom UI toolkit. Do not require MAUI to run portable tests.

## Data/model

- Stable GUID for artwork, immutable player GUID from host; mode enum stable strings (free-draw, coloring-book, learn-to-draw, mirror-magic, stamps-stickers), title, created/updated UTC, finished timestamp, duplicate provenance, canvas dimensions/paper, immutable content ID + revision, mode metadata (step/trace, pattern/axes, stay-in-lines), artwork revision. Settings local per profile.
- Renderer: one opaque base, optional transparent template line overlay and optional region ID map, one editable transparent raster. UI-only guide layers separate. Art composition order base -> paint -> immutable ink. Sticker/brush/fill write only paint. Clear alpha reveals base. No user-visible layer editing. Brush samples tracked in artwork coordinates, tool/color/size, random seed and symmetry locked at gesture start; no setting mutations mid-gesture.
- Interaction state machine: Idle -> PreviewStroke/PreviewPlacement -> Commit/Cancel -> Idle; viewport gesture mutually exclusive. Fill/button on release triggers atomic action. During pointer capture, render preview without mutating committed state, or use rollbackable dirty tiles. On release, one command with before/after dirty tiles. Use fixed-distance sample interpolation (e.g. spacing min(3px, width/4), including endpoints) and stroke start dot; preview/commit use same samples, deterministic generation. For marker union coverage (and symmetry) use one gesture coverage buffer to avoid self-opacity buildup. Texture uses per-gesture seed and art coordinates; no per-frame RNG. Clamp/sanitize all coordinates, including off-canvas and NaN. No infinite undo/log replay.
- History: per open editor, bounded up to 50 committed actions AND 48 MiB of actual before/after tile buffers incl. metadata; evict oldest first, never evict current art. Dirty tiles 128×128 nominal; encode changed tiles losslessly where beneficial; high-cost single action must remain undoable (max canvas ~9 MiB each full before/after RGBA), ensure full action within budget. One clear/fill/stroke/sticker/background change one history item. No-op does not create history or clear redo. Undo restores exact pixels/metadata; redo restores exact after, not resampling. History ephemeral, not saved. On navigation to a different art flush then dispose history. New action after undo discards redo.
- Viewport: fit aspect ratio based on drawable pixel extent and display density. Transform art->view and inverse once per event; when zoom/pan/rotation change, update viewport, never bitmap. Refit on layout change; retain zoom center where practical. Clamp visible fraction; orientation doesn't resample. UI guides not part of snapshot.
- Fill: precomputed region map in coloring; free/lesson/scene use bounded 4-neighbor queue/scanline with visited bitmap, composite source frozen before fill. Avoid recursive stack flood. Cancel safely if superseded/closed; ensure no partially committed fill. Brush/sticker clipping matches region mask. Fill preview not mandatory for immediate bounded result.
- Content: data-driven catalog, content IDs immutable, schemas/validators from CONTENT.md. Decode untrusted data within limits even for bundled content. Render thumbnails ahead of time and cache; no per-frame file decode. Prefer native bitmap/image assets for complex content; deterministic rasterize sources in authoring pipeline, not arbitrary SVG scripting in app.

## Threading and resource limits

UI thread owns active editor, gestures, committed paint and visual state. Renderer can use a separate controlled worker for expensive fill/thumbnail/save using immutable copies or exclusive transaction; no shared mutable bitmap races. Return result on dispatcher only if same artwork/session revision is still active; stale completions discard. Never await client from host callback (client serializes transitions). Encode snapshots off UI thread, serialized save writer per active player. Use one pending most-recent immutable snapshot, ordered revisions, bounded retries. Final close flushes latest revision even if earlier save in progress. Never permit earlier save to overwrite newer. Dispose Skia objects/surfaces/streams deterministically, release editor cache on leaving, cap gallery thumbnail cache (~24 MiB) and decode thumbnails lazily. No global bitmap per gallery item. Keep memory target <180 MiB art-engine working set (excludes OS/runtime), verify on smallest target. One square RGBA plane ~9 MiB.

- Target sustained 60 FPS on supported reference devices for ordinary strokes; adaptive rendering at lower frame rate if necessary, never drop committed input, no full-size encode each pointer event. Aim perceived input-to-mark <50 ms p95; fill <250 ms p95 typical template; save off UI thread, launch/menu usable ~2 seconds on a representative modern phone. These are measurable goals, not guarantees; record device, method, failures. Use invalidation/coalescing, dirty bounds, one allocation per gesture where possible; no permanent timer when idle except save due.
- Handle low-memory, disk full, missing/corrupt content and app interruptions. Block editor input during exclusive save-close; retain unsaved art on failed writes. Show concise retry message, not a crash or silent reset. Snapshot and storage limits documented in SAVES.md.
- Native OS share/file export only, no general storage permissions, no network, no analytics. English string resources (.resx), named content label keys, accessible controls and theme resources. Time warnings and policy from actual shared shell.

## Testing seams
Pure geometry/transforms, gesture-state transitions, tool selection and reward criteria in Core; deterministic raster fixtures against Skia; storage fake filesystem/failure injection and property tests; App integration through actual packages and synthetic profiles. Use small fixture dimensions for unit tests (production dimensions validated separately), compare pixel buffers/hashes and manual visual output, not just non-null. Every action must leave prior save readable on failure. Test engine without Family only in non-distributable test harness; no shipping bypass.
