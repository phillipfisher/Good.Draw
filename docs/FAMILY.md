# Good.Frame and Good.Family integration

This app is participating in the Good Games ecosystem. **Use the real Good.Frame shell; do not implement a standalone alternate launch path to circumvent family policies.** All family identity/parental administration is in Good Family. Use pinned upstream APIs and validate actual behavior. Good.Draw owns only its artwork, local settings, earned/equipped frames, and game-specific progress. No reads/writes of Family storage, no own profile PIN or family PIN screens, no user-creation flow, no cloud.

## Runtime catalog request (separate authorization)

**Done upstream:** Good.Frame lists `good-draw` since roster revision 2 (`1a6a087`). The request below is kept as history. The signed cross-app check is still open.

The observed portfolio registry reserves `good-draw`; Good.Frame runtime catalog rev 1 lacks the entry. Good Family permits unknown IDs by default (unless explicit policy exists); do not claim the parent can designate Good Draw in its catalog until actual roster change is verified. Proposed entry, subject to separate owner authorization and actual latest catalog schema:

```json
{"id":"good-draw","name":"Good Draw","description":"Drawing, coloring, and creative activities.","status":"planned"}
```

In Good.Frame, add permanent ID ledger entry and roster record, bump revision from current value by 1, run catalog tests and check Family refresh and bundled snapshot behavior as appropriate; no invented store links, no status released until live evidence. Good.Games registry remains its own owner-controlled record. Good.Frame docs currently specify PR for catalog maintenance; only the separately assigned maintainer follows that repo's then-current workflow. This handoff does not edit either repo. Engineering may implement against reserved `good-draw` in local tests, but passing the roster and signed cross-app gate is mandatory before release; do not register another game's ID.

## Prevent In-Game Deletes

Follows [Good Family's guide](https://github.com/phillipfisher/Good.Family/blob/main/docs/DELETE-PROTECTION.md). Move to Trash, Delete forever and Clear drawing go through `PlayerPage.ConfirmDeleteAsync`, which asks `FamilyDeleteGuard` first and then shows the usual question. The buttons look the same for every player. Undo, the eraser, Restore, Duplicate and changing paper never ask. Any new action that destroys art must use the same method.

## Composition and actual callback surface

At snapshot, use Good.Frame package only (brings Good.Family.Client/Core/Storage). Verify before writing:
- `builder.UseMauiApp<App>().UseGoodFrame<DrawGame>("good-draw", theme, strings)` plus actual SkiaSharp MAUI init; `App.CreateWindow(...) => shell.CreateWindow("Good Draw")`.
- `IGoodGame : IGameProfileHost` has `Page CreateMainPage(ProfileSummary player)`. Return NavigationPage around Good Draw menu after successful LoadAsync. Shared shell creates page only during playing state. Use actual ProfileSummary GUID.
- `Task<GameProfileInfo> GetInfoAsync(Guid id, CancellationToken ct)`: read-only summary (optional “3 drawings” from safe cached/manifest count, no art previews/title/private names) + equipped frame. No folder creation or mutations from picker. If unreadable, return neutral summary safely (do not assert data lost).
- `Task LoadAsync(ProfileSummary profile, CancellationToken ct)`: verify eligible shell path, open PlayerFolders.Open(id), load settings/reconcile gallery and pending receipts; don't accidentally create data under wrong GUID. Throw on irrecoverable read error for profile state, preserve originals and let shared UI report.
- `Task SaveAsync(Guid id, CancellationToken ct)`: persist current owner if matching; background flush. Set editor input disabled until validated resume. Keep active model if appropriate.
- `Task SaveAndCloseAsync(Guid id, SessionEndReason reason, CancellationToken ct)`: immediately freeze all editor input, cancel/settle in-flight actions and save latest committed work, settings and receipts before returning. Throw on failure; keep model for retry. Contract states calls serialized and on UI thread. Never await a FamilyClient call from these callbacks. A mismatched/session-stale callback must not mutate another player's files. Idempotent retry. Dispose previous canvas, gallery/cache, exports and stale dialogs after success.
- `Task<bool> HasPreProfileDataAsync(CancellationToken ct)`, `Task<MigrationResult> MigrateAsync(MigrationRequest request, CancellationToken ct)`: use actual PlayerFolders helper; new game has no pre-profile legacy. Android local standalone ID migration still required by actual client. Do not merge/overwrite nonempty directories or erase either copy; use real conflict resolution and set-aside behavior.
- Use PlayerBadge on menu with locally selected AvatarFrame, not in editor. Switch via shell.SwitchPlayerAsync and only after session save. Use FamilyNotices on editor/menu where appropriate; no own time counters/parent modals. For background, resume, inactivity, expiry, blocked, lock or StoreUnavailable, follow actual client state and shell lifecycle; design app-level input gate to close immediately when session ending/save failed. Respect real state changes and cancel stale editor/export callbacks with session generation. Test race: expiry while drawing, filling, saving, share sheet/Done modal, switching, orientation. No child can keep painting after session ends.

## Platform gates

- iOS/iPadOS: App Group `group.com.phillipfisher.goodgames`, actual entitlement file and CodesignEntitlements; confirm registered bundle ID, team, enable group and provisioning before distribution. Missing entitlement must surface error, not spawn a new Player.
- Android API 26+: package's signature-protected provider and manifest entries; same signing key for all games + Good Family; verify Play App Signing choice before first Play submission. Standalone only when actual provider truly absent, as upstream contract; no fallback for installed but unauthorized/corrupt/unavailable store. Test absence, installation migration, conflict, uninstall, reinstall and shared backup restore.
- Windows 10 1809+: unpackaged as actual Good.Frame/Family implementation requires; use shared per-user store via package only. Test default store with multiple apps, not just development override. No MSIX workaround.
- Good Family optional across supported platforms; default Player only per contract and no bypass of PIN/blocked/expired profiles. Archive/deletion keeps game art, restoring same ID reconnects; leave other players' files untouched. Temporary Family PIN time extension handled by client only; no game-level bypass. No daily activity/report screens.

## Optional game-owned avatar frames

Three original transparent square frames (center unobstructed) are earned permanently, no locked art, no ranking, no pressure, not shared between games and never included in family backups. Use shared `AvatarFrameState`, `AvatarFrame`, `FrameRewardPage.ShowAsync`, `FrameGalleryPage` and PlayerBadge/Frame in GetInfoAsync; verify exact signatures against package. Author original images from design directions:
- `first-splash` — **First Splash**, cheerful paint dots around outer ring. Earn on first original artwork deliberately marked Done with meaningful painted content or deliberately changed paper; opening a blank and tapping Done alone is not meaningful for rewards.
- `curious-creator` — **Curious Creator**, little stars and colored crayon nibs. Earn after original meaningful finished pieces in three distinct creative modes (gallery not a creative mode).
- `rainbow-studio` — **Rainbow Studio**, subtle rainbow arc and tiny swatches. Earn after 10 distinct original meaningful completed artworks; no score display, teaser or mandatory progress bar. No daily cap or time pressure.

A duplicated artwork never counts (immutable duplicateOf), undo/removing marks prior to finish cannot produce credit from an unchanged template. Define meaningful as actual difference from pristine template/paper (paint buffer nonempty with visible changed pixel OR intentionally changed paper base); test erasing everything before Done. Persist first-finish eligibility once on archive (immutable modeState-independent completionReceipt {eligible:boolean, mode:string} on first Done; see SAVES.md). Never grant multiple times from editing, undo, repeated Done, renaming, restoring, duplicating or copying files. For first Done on blank/duplicate mark finish but receipt eligible false irreversibly; original players may create another piece freely. Profile ledger deduplicates IDs, counts distinct eligible completions and modes, keeps achievements after trash/permanent deletion. Save artwork first, profile receipt and frame earned state second; reconcile successful archive receipts on startup before deleting/compacting. Never grant reward merely because a user switched modes.
- Only after durable earned update, show small shared notification with preview and Equip Frame / Maybe Later. Do not auto-equip. If several unlocked together, queue once without interrupting drawing, present on Done/gallery/menu when eligible; Skip/close cancels prompt. Persist announcement receipt before presentation for at-most-once; if process dies between persistence and display, frame remains available in gallery (report acceptable). Do not show if session ending; no recurring notification nag. Equipped value persisted before badge update. Frame gallery lists earned plus No frame only. No custom shared avatars, profile edit or admin view.

Do not claim physical interoperability, signed enrollment or catalog readiness from upstream emulator evidence. See ACCEPTANCE.md.
