# Artwork storage, formats and recovery — v1

Design contract; no format implementation exists yet. Keep it straightforward: files owned exclusively by Good.Draw, versioned, locally recoverable, no shared database, import service or cloud. Good.Family never enumerates artwork. No player identifiers in export/telemetry.

## Player namespace

Use `Good.Frame.Players.PlayerFolders` rooted at the app's own private AppDataDirectory/good-draw-data with no pre-profile directory for this new game. Each active player sees only their immutable GUID namespace. Inside:
```text
players/{profile-guid}/
  profile.json                  # settings, recent swatches, durable earned frame state + receipts
  profile.prev.json             # last known good
  artworks/{artwork-guid}.gooddraw
  artworks/{artwork-guid}.prev.gooddraw  # last known good per artwork
  trash/{artwork-guid}.gooddraw
  trash/{artwork-guid}.prev.gooddraw
```
Temporary files use unique same-directory names (not visible in gallery). Keep exports in private temporary cache scoped to active session; clean orphan export files next launch. Never put real profile data/photos in git. When shell returns profile picker, release thumbnails, streams, editor and session references; previous player's data must not remain visible. No pre-profile data except legitimate migrated local IDs; use PlayerFolders helper. Save adoption preserves conflicts and all art/settings/rewards.

Gallery index is derived, not authoritative: scan validated manifests + thumbnails lazily (cache optional, reconstruct). Corrupt manifest/thumbnail shows recoverable card, not a fabricated empty drawing. Never auto-delete an art project to reclaim space. Trash moves whole artwork + previous snapshot with idempotent recovery: active/trash disposition determined by current primary location, previous sibling can be reconciled after crash, conflicting primaries preserve both in recovery, don't overwrite. Restore same ID only when target absent; conflicts go to explicit recovery with both copies intact. No automatic expiration. Permanent delete removes current and previous only after confirmation, but retains earned achievements/receipt ledger. Do not expose generic folder deletion of other players.

## Native snapshot

`.gooddraw` is an internal ZIP archive, **not** a public import feature. Store path derived from validated GUID only. Archive one whole artwork per atomic replacement. Use UTF-8 JSON, string enums, stable lower-case IDs, PNG lossless 8-bit, sRGB, alpha where needed. No executable files or remote references. Entries exact names; version 1 requires manifest.json, paint.png, base.png and thumbnail.png; optional immutable ink.png, regions.png, lesson.json per mode. Preserve original content revision as embedded render-ready base/ink/map/lesson. Sticker pixels flattened into paint; sticker source need not be present to reopen. Signed/checksum content verification at build not security theater.

### manifest.json example (illustrative; actual files need validation)
```json
{
  "schemaVersion": 1,
  "artworkId": "b0e2a2f6-fd11-4ea7-a902-a458171dc29c",
  "revision": 7,
  "mode": "coloring-book",
  "title": "Busy Bee",
  "createdUtc": "2026-12-24T12:00:00Z",
  "modifiedUtc": "2026-12-24T12:03:04Z",
  "finishedUtc": null,
  "duplicateOf": null,
  "completionReceipt": null,
  "width": 1536,
  "height": 1536,
  "paperColor": "#FFFFFF",
  "content": { "id": "busy-bee", "revision": 1 },
  "modeState": { "stayInLines": true },
  "files": {
    "base.png": { "sha256": "<64 lowercase hex>", "bytes": 123 },
    "paint.png": { "sha256": "<64 lowercase hex>", "bytes": 123 },
    "ink.png": { "sha256": "<64 lowercase hex>", "bytes": 123 },
    "regions.png": { "sha256": "<64 lowercase hex>", "bytes": 123 },
    "thumbnail.png": { "sha256": "<64 lowercase hex>", "bytes": 123 }
  }
}
```
No player GUID/name in manifest; folder is the ownership boundary. Manifest revision positive monotonically increasing per artwork write. UTC timestamps for sort and metadata only, not family time. Artwork dimensions allowed 1536×1536, 1152×1536, 1536×1152; coloring, lesson, symmetry and bundled scene squares. Validate title trim/nonempty max 80 Unicode scalar values, reject control chars/path separators from names or sanitize for filenames; default title derived from localized mode/template. All timestamps valid ISO 8601 UTC; created <= finished/modified under normal clocks; tolerate wall-clock rollback by clamping modified to previous (don't use it as authorization). duplicateOf nullable original GUID, immutable, no circular traversal required. finishedUtc once set stays set on editing; duplicated art clears finishedUtc but records duplicateOf. completionReceipt is null before first Done, then immutable {eligible:boolean, mode:string}, persisted with that first completion (see FAMILY.md); receipt and finishedUtc must agree. Duplication clears the receipt.

- base.png: opaque canvas-sized paper/scene; for Free Draw paper color reflected in base. Paint PNG canvas-sized straight alpha on disk (Skia premultiplied in memory with correct conversion); color data for transparent pixels normalized. ink.png: transparent line art only coloring. regions.png: RGB 24-bit exact non-antialiased ID map for coloring; ID = R<<16 | G<<8 | B, zero reserved for ink/non-target; Frame artwork is not included in region data. All regions including background positive; region metadata stored in modeState.regionLabels [{id,labelKey,fallbackLabel}] in actual coloring saves (omitted from example for brevity), covering distinct nonzero IDs, bounded max 512. Freeze localized fallback labels; use current translations if available. No alpha or color-management conversion of IDs.
- lesson.json: validated compact vector guide data and cumulative step metadata, bounded primitive geometry as per CONTENT.md; no URLs/scripts; renders every step without updated catalog. Lesson modeState step (0-based in range), traceEnabled/guideVisible. Symmetry modeState preset stable ID and axesVisible. Stamps scene content identifies original base; free draw/mirror content null. Other mode state keys absent. Store canvas metadata needed to reopen; last selected tool/color can be per-profile settings. UI pan/zoom reset to fit on reopen.
- thumbnail.png: longest dimension 384 px, aspect-preserving, opaque final composition (no guides), generated from same snapshot revision. Export full-sized final composition separately (not thumbnail).
- ZIP standard store/deflate only; entry allowlist, no dirs/nested paths, duplicate/case collisions, encrypted/archive bombs, absolute paths, traversal or symlink entries. Limit archive file to 64 MiB, summed declared and actually streamed expanded entries to 64 MiB, each PNG <=16 MiB, manifest <=128 KiB, lesson JSON <=256 KiB, max entries 8 (manifest + up to 7 named entries; mode-specific set validates), decoded dimensions checked before bitmap allocation, per-player file count unlimited subject to storage, enumerate lazily. Hash bytes (SHA-256) against manifest, verify exact size and dimensions, supported color/alpha; future version read-only/error, never overwrite.
- Profile JSON schema v1: game settings (theme, littleHands, motion, toolbarSide), recent colors max 8, last selections by mode, lastInProgressArtworkId optional, frames {earnedIds, equippedId, announcedIds}, durable achievement receipts (artwork ID and mode, finished first time; no name/art content). Bounded input JSON size (e.g. 8 MiB), unique IDs, future versions preserve and do not reset, repair only explicit recovery. Store frame milestones monotonically. If receipt ledger grows, compact to minimal monotonic counts/mode set only after all corresponding files reconciled (not necessary in v1; cap must surface recoverable error, never drop earned state). IDs in profile save never exported or logged.

## Atomic writer and lifecycle

1. Idle editor can autosave a dirty committed snapshot 2 seconds after last completed action, and at least every 10 seconds during consecutive committed actions (if device active). Do not encode every point; never save temporary sticker/gesture preview. Persist after Done, explicit export/rename/duplicate/trash, editor back, app background, profile switch, lock, expiry, archive/deletion and close. No dirty art? Don't create a blank project unless intentionally marked Done; initial blank back creates nothing. A true paper change or mark is meaningful.
2. Snapshot latest committed revision + metadata on UI owner; writer serializes separately with cancellation, same-directory temp, flush (durable platform API where practical), validates archive/checksums, preserves old valid primary as prev, atomic same-volume rename/replace. Do not delete last good primary first. Use File.Replace or platform-supported atomic replace tested; if backing up before replacement, copy to temp and atomically replace previous, then atomically replace primary. No earlier revision can overwrite later. Keep previous until new primary validated. Clean orphan temp safely after reconciliation; never trust a temp as primary without validation and explicit appropriate recovery. On disk-full show “Couldn’t save. Free some space and try again.” Retain unsaved work and old file, retry explicitly/next checkpoint. No silent fallback/reset.
3. Back while drawing: finish captured brush/eraser at last valid point into one action and save; cancel incomplete tap fill/sticker and viewport gestures. OS lifecycle/policy interruption same rule: set input blocked synchronously, finalize visible in-progress stroke (not arbitrary system cancel during normal gesture), cancel noncommitted placement/fill or discard stale results, snapshot and flush. On app suspension use real Good.Frame lifecycle callbacks; on hard crash only committed checkpoint is guaranteed, aim <=10s loss plus any never-completed gesture. Do not claim zero-loss after process kill. No background painting or continued drawing while blocked.
4. Host SaveAsync on background saves, retains current session model but disables input until actual foreground eligibility recheck permits it. SaveAndCloseAsync disables input and cancels tasks, finalizes/saves latest once; only then dispose references, end. Throw on failure and retain in-memory work for retry with gameplay blocked per client. Retry idempotent. Never call back into FamilyClient while inside awaited host callback. Plain editor back stays in same eligible Family session; no switch until menu.
5. On load validate current, then last-known-good. If primary corrupt and previous valid, show recovery notice and offer restore/copy; archive corrupt primary for later recovery, never overwrite without informing. If both corrupt/newer, keep both, show recovery/help; other valid gallery entries remain accessible. An invalid profile state file may block profile load via host failure; don't replace with default while state is unknown. Update migrations from v1 only with staged validated conversion and old format backup, tested fixtures. Never partially load/overwrite unsupported save.
6. Duplicate copies current art pixels/metadata under new ID, reset finished, duplicateOf original; preserve immutable template embeds; fail atomically without gallery ghost. On finish commit archive first, then reconcile durable frame receipt in profile save (FAMILY.md). Before trash/delete, reconcile any pending receipt so a completed achievement cannot be lost. Persist frame profile update atomically separately; idempotent startup reconciliation handles crash between writes. Store in-progress pointer only after artwork primary persisted, derive last modified fallback when stale.

## Storage settings and limits

Show current active profile's art/trash disk usage, “Open Trash,” and simple guidance to export before deleting. Do not delete files for another player, assume disk quota, impose a play limit, or automatically purge works. Limit archive/decoded sizes per project and memory history, not number of creations. Share/temp caches may be cleaned automatically, authored art never. OS uninstall/reset can remove game data; explain before irreversible OS actions and do not promise cloud backup. Normal platform backups may include local art per OS; no app-operated synchronization. Export PNG is not editable backup.
