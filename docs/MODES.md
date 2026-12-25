# Gameplay and tool contract

All drawing happens on an opaque paper composition with an editable transparent paint surface. Art is never stretched to the screen. Every action is optional, every mode is open, and all templates are usable without tutorial text. Use consistent toolbar semantics across modes.

## 1. Free Draw

- Main menu Free Draw starts a new 1536×1536 white paper and default Brush, medium size, joyful blue. Allocate an artwork ID only when the first meaningful action is committed (or deliberate Done (including an intentionally blank piece, which cannot earn a frame)); mere open/back must not litter gallery.
- Paper chooser in More: Square (1536×1536), Tall (1152×1536), Wide (1536×1152); White, Cream, Sky, Blush, Midnight paper. Geometry only before first paint action; after art exists offer “New paper” to create another artwork and preserve old.
- Brush, crayon, marker, pencil, rainbow, eraser, fill and stickers available. Paper color is an undoable action and does not erase paint; changes only background. Draw along edges, no infinite canvas or accidental panning while drawing.
- No hidden snapping, mandatory outline, fill correction, objectives or feedback on artistic quality.

## 2. Coloring Book

- Three visual shelves: Simple, Classic, Detailed. Categories/tags Animals, Nature, Everyday, Seasons, Patterns; “All” first; grid thumbnails show real outlines. Reopening a catalog template always starts a new page; optional “Continue” tile for last in-progress artwork of that template.
- White paper, original opaque line-art drawn on an independent immutable overlay. Each visible bounded shape (and background) has a stable nonzero region ID in a raster region map at artwork resolution; zero is ink/ambiguous boundary. Fill operates on the selected region as a whole (including changing a prior color), not arbitrary flood fill of displayed pixels. A tap on ink does nothing; no punish effect. Fill applies one color, replaces paint inside that region, never touches another region or outline. White is a real paint color, not eraser; eraser clears paint alpha back to original paper. No percentages or mandatory colors.
- Default Little Hands and standard preset: Fill selected, Stay in the lines on. On with brush/marker etc: first touch selects region ID; brush samples are clipped to that one region for entire gesture. On ink, do not commit; crossing region boundary during that stroke is clipped, next stroke can start elsewhere. Off: paint freely under intact ink, fill still uses region. Clear page confirm resets paint only as one undoable action; original template remains.
- Optional accessible “Color a shape” panel lists authored region labels (e.g. “Left wing”) with preview/focus highlight and chosen swatch; one accessible activation fills it. Region names are stable and localized. Very dense pages group regions by object. No requirement to visually distinguish similar hues.
- Finish whenever happy; unfinished coloring accepted. Detailed designs use smaller regions without precision difficulty because fill supports taps and named region targets.

## 3. Learn to Draw

- Choose subject and tier (First Shapes, Fun Shapes, A Little Detail). Lessons 3–7 steps with cumulative original constructed paths and a short instruction label such as “Draw a circle.” First step visible on open; preview card shows final example. No autoplay.
- Workspace has collapsible reference strip (tablet side panel; phone above art); Previous / Next, current step count, reference image and Trace helper toggle (off standard initially, on Little Hands by default). Trace helper shows faint cumulative guide behind paint; reference/guide paths are non-interactive, no marks are inserted into user's art automatically.
- Next reveals next reference/guide stage, not a correctness check. Previous returns stage without deleting any art. User may draw in any order, use any color or jump to final step. Show example optionally; no overlay in saved/exported art. Review mode “Hide guide” persists in artwork session metadata. Final step offers Done or Keep drawing. Finishing before final step allowed; no grade, fail, timer or forced tracing. Undo/redo affects artwork; step navigation is not undo history.
- Blank canvas composition, all freehand brushes/eraser/stickers/fill available. Guide invisible in thumbnail and exported file. Guide changes must not change paint. Retain step and trace setting across reopen, resize, and orientation.

## 4. Mirror Magic

- Seven presets: Mirror (left/right), Up & Down (top/bottom), Four Corners (both mirrors), Pinwheel 4 (90° rotation), Flower 6 (60°), Star 8 (45°), Kaleidoscope (4 rotations + reflected counterparts, 8 transforms). Square 1536 canvas with center (767.5,767.5), axes visibility toggle. Default Mirror; start with a stroke on one side and see exact companion stroke on opposite side.
- Coordinates in canonical artwork pixels: for width W, height H, transform around center ((W-1)/2,(H-1)/2) for pixel coordinates. Reflect x/y using W-1-x/H-1-y. Radial rotations around same center using standard 2D rotation; Kaleidoscope reflect across vertical axis before 0/90/180/270 rotations. Clip to art bounds. Distinct transforms per gesture; draw transformed points, not screen pixels. Use same color, texture seed, relative arc length and brush size for each replica. Composite all replicas of a single gesture once (union coverage at crossing centers/axes; no unintended extra opacity). Preview and history identical. Exact center is a dot, not a visible pile of stamps.
- Pattern changes affect future strokes only; axes are UI-only and never exported. Symmetry applies to brush, crayon, pencil, marker, rainbow, eraser and stamps. Stickers reflect/rotate with transform consistently. Fill not offered in this mode (ambiguous expectation), no placeholder. Undo/redo one entire synchronized gesture, not each replica. Switching pattern is a session setting, not artwork mutation.
- No mathematical labels required for a child; illustration and names communicate pattern. Adult can pan/zoom and toggle guide. No technical angle controls.

## 5. Stamps & Stickers

- Choose Blank, Garden, Undersea, Woodland, Space, Farm, Seaside, Winter Village or Birthday Table; 8 original scene backgrounds plus blank. Scene is an immutable composition; never treat a background as editable paint. All have a broad uncluttered placement area and optional freehand tools.
- 40 original assets, organized Animals, Nature, Everyday, Space & Magic, Celebrations. Illustrated sticker option full-color; a subset includes single-color stamp silhouettes tinted with selected swatch. All immediately available; no collectible gating. Choose sticker, size (Small/Medium/Large: nominal longest dimension 96/180/300 px), optional rotate step of 45° in expanded tools. Default medium, rotation zero; show current size symbol and preview.
- Tap canvas to place centered sticker on touch-up. Drag a single preview before release; stamps do not trail automatically. Clip at canvas edges. Cancel gesture or start multi-touch before release = no placement. Sticker composites into paint raster, so undo or erase is how to change it; no layer/object selection or handles. Erase clears all user paint at that spot, never base scene. Use repeat taps for many stickers. Switching stickers resets rotation and uses last selected size. In Little Hands, category + illustrated sticker buttons, one large size default, optional size toggle, no rotation.
- Accessible “Place sticker” mode: choose top-left/center/bottom-right etc in 3×3 placement grid, then Place; this is equivalent to one tap at the grid anchor. Keep available in standard and Little Hands without requiring drag.
- Optional use stamps in Free Draw, Coloring (clip only when Stay in the lines on and gesture begins on valid region), Lessons and Mirror according to common engine semantics. Sticker canvas previews must never be burned into saved art until commit.

## 6. My Gallery

- List newest modified first, stable tiebreaker artwork GUID. All / In progress / Finished filter; optional mode filter in expanded menu. No daily rankings or progress comparison. Large thumbnails and title with simple mode icon. Scroll virtualized. Continue last in-progress item on main menu only when it exists.
- Tap card opens original mode and exact artwork/guide; not destructive. Long press or explicit More opens Rename, Duplicate, Export PNG, Move to Trash. Opening a finished piece does not remove Finished status, modifying keeps it finished; Save status still shows. Duplicate has new ID and is In progress, does not duplicate milestone eligibility: copies never count for first-finish rewards (see FAMILY.md). Delete/Trash confirm scope (“Move this drawing to Trash? You can restore it.”).
- Trash shows only active player's trashed works, Restore plus Delete forever (separate strong confirmation); no timed expiration/no silent eviction. Clear Trash not required; if provided, show count and explicit confirmation. Corrupt/unavailable thumbnail uses neutral placeholder + Recovery action; never treat corrupt artwork as empty.
- Export current full-resolution PNG to OS save/share sheet after local save, without guides, menus, metadata, or profile identity. Export filename is sanitized artwork title + short opaque artwork ID (or default title); do not include name. No background upload, no share-to-public preset, no photo library permission for saving via system picker. Keep explicit export behind deliberate More action; not presented mid-drawing. Cancelling share changes nothing.
- For export of a finished or unfinished piece, save latest first, render composed paper/background+paint+ink, no transient cursor/guide/selection, using a temporary private file and cleanup on completion/next startup. On Windows use system file picker, not an invented file-sharing destination. PNG export is flattened and non-destructive; no editable import in v1.

## Shared tool palette

| Tool | Behaviour |
|---|---|
| Brush | Smooth opaque round stroke, gentle interpolation; default M. |
| Crayon | Textured opaque pigment with deterministic seed, visible paper grain, coverage union. |
| Marker | Broad translucent flat/round ink, opacity ~55%; continuous stroke does not darken from overlapping sample spacing; separate gesture can layer. |
| Pencil | Fine round line ~85% opacity; relative size scale below. |
| Rainbow | Smooth cycle through red, orange, yellow, green, cyan, blue, purple, pink; deterministic distance-based interpolation; ignores selected hue; no audio/animation. |
| Eraser | Clear paint alpha, reveal immutable base; same gesture/replay/undo semantics. Never just paint white. |
| Fill | Coloring region replacement as above; free/lesson/scene: contiguous 4-neighbor fill of visible composite RGB within max-channel distance 12 of seed color, using immutable pre-action sample and bounded visited set; no diagonal leaks, no-op if replacement already identical; applies only to paint layer. The soft edge pixels (up to 2 px) of a clearly different line keep their share of the line and take the new color for the rest, so that no seam of the old color remains. |
| Sticker | One committed placement, preview then release; no drag stamping. |

Nominal brush sizes in artwork pixels S/M/L = 8/24/64, pencil = 3/7/15, marker = 14/36/84, eraser = 12/36/96. Crayon and rainbow follow brush widths. Show visual width preview; Little Hands defaults L (Brush/Crayon/Eraser), Fill or medium/large sticker. Selected color has check mark and name accessibility; Rainbow and Eraser visibly indicate hue is unused. Recent swatches deduplicated, most recent first, max 8. Undo/redo per completed action, undoable paper color, clear and fill. New action clears redo. Do not persist undo across closing editor/process (show briefly in help); current artwork always persists. Clear artwork requires confirmation; preserve selected settings and prior state in history. No multi-finger painting in v1.
