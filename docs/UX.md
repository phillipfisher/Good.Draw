# UX, visual design and accessibility

## Design direction: a bright, calm art table

Warm paper, generous whitespace, friendly rounded shapes, bright tactile art materials, legible dark ink. It should look like a beautiful family art kit, not a preschool classroom or a professional toolbar. Game artwork is original and simplified, not all juvenile. Follow Good.Games' shared shell and canonical family icon treatment; no dark gradient everywhere. The color swatches are artwork tools, not theme indicators.

Use system sans-serif (native scaling), real labels and consistent touch targets. The following are game-specific proposed design tokens decided for implementation; test actual contrast, including disabled/focus/high-contrast states. They do not change Good.Games' global tokens.

| Role | Light | Dark |
|---|---|---|
| App surface | #FAF7F0 | #191C2E |
| Card/tool surface | #FFFFFF | #272C42 |
| Text | #222638 | #F7F5EF |
| Secondary text | #545B6D | #C4CBDA |
| Outline | #CFD2DA | #646D86 |
| Primary action | #365CC4 (white text) | #A6B8FF (#172146 text) |
| Focus/selected outline | #254BAE | #B7C8FF |
| Success/save | #246748 | #9DDDB2 |
| Error | #A12C36 | #FFB5B6 |
| Canvas surround | #E7E2D9 | #111421 |
| Paper white (art) | #FFFFFF | #FFFFFF (art never changes with theme) |

Palette default named colors (fixed order); include check mark/ring and semantic selected state. Use swatch-specific black/white check contrast, not white everywhere. Palette does not alter artwork on selection.

| Group | Colors |
|---|---|
| Bright | Red #E84E4D, Orange #F28A35, Yellow #F7CF42, Lime #A5C94B, Green #38A65D |
| Cool | Teal #26ADA6, Sky #63C5E8, Blue #365CC4, Indigo #5F64B5, Purple #935AC1 |
| Soft | Pink #F184AD, Peach #F7B28F, Lavender #C3B2E7, Mint #A9DFC5, Pale yellow #FAE7A0 |
| Neutrals | White #FFFFFF, Cream #F4E7CB, Brown #A46B47, Gray #818895, Black #242632 |

Default blue; paper backgrounds White #FFFFFF, Cream #FFF6E4, Sky #E7F4FB, Blush #FCE7EF, Midnight #242632. Custom color opens an optional sheet with hue strip + saturation/lightness sliders, obvious sample, Apply/Cancel; keyboard/screen reader alternatives to a color plane. No technical RGB/hex UI needed. Store as sRGB opaque RRGGBB. Recents are active-profile only; Reset settings doesn't erase art or frames.

## Navigation and screens

Native MAUI/XAML layout/chrome, Skia canvas + content thumbnails. No screenshot-as-interface. Use adaptive Grid, scrollable lists, virtualized gallery. Use Good.Frame PlayerBadge, FamilyNotices and frame UI where applicable. Profile picker/PIN/lock/extension flows belong to Good.Frame/Family, not redesigned here.

| Screen | Contents and actions |
|---|---|
| Shared startup | Actual shell: eligible remembered profile or picker, PIN/policy/store error, etc. No extra startup wizard. |
| Main menu | Good Draw title, active PlayerBadge, Settings. Primary large Free Draw card; the other five destinations accessible in a 2-column phone grid / 3-column wide; Continue last unfinished if any. Use original illustrated visual glyph per mode, with text. No duplicated heading or decorative badges. |
| Coloring selection | Back, concise title, Simple / Classic / Detailed + All, content grid of true line thumbnails, filter optional. Each thumbnail selectable and labeled. |
| Lesson selection | Back, tiers, tiles with final sample and short title; no locks or score. |
| Mirror selection | Back, 7 visual previews of transformed brush strokes; immediate open on tap. |
| Sticker selection | Back, 9 visual scenes incl. blank; all accessible. |
| Editor | Back, short mode title or artwork title, visible undo/redo, Done. Canvas dominates. Tools/swatch bar and compact More sheet; mode-specific auxiliary controls only. Save status unobtrusive, warning banner above canvas. |
| Done | Commit save. In editor show a quiet saved confirmation (not a required modal); optional “View in gallery,” “New drawing,” “Keep drawing.” No forced next screen; frame prompt only for newly earned frame. |
| Gallery | Artwork preview cards, optional filters, explicit More, Trash; newest first. Empty state “Make your first drawing” and Free Draw action. |
| Gallery detail | Reopens actual editor. More menu: rename, duplicate, export, trash. |
| Trash | Restore, Delete forever, accessible confirmation; no auto purge. |
| Settings | Little Hands, toolbar side on wide displays, Appearance System/Light/Dark, Reduce motion System/On; help, frames, storage usage/Trash and About. No audio/haptics toggles in silent v1. |
| About | Name/version/license/source links, actual privacy/support URLs only when verified, simple “Good games. No ads. No strings attached.” Good Family CTA using verified launcher. No portfolio ad banners. |

### Portrait phone (schematic; not screenshot)
```text
┌────────────────────────────────┐
│ ‹  Free Draw       Undo Redo ✓ │  48+ touch targets, wrap at large text
│ Saved                          │  status only when useful
│ ┌────────────────────────────┐ │
│ │                            │ │
│ │        PAPER / ART         │ │  aspect fit, flexible, pan/zoom
│ │        (no overlay)        │ │
│ └────────────────────────────┘ │
│ Brush  Crayon  Erase  More     │  selected tool visibly checked
│ ● ● ● ● ● ● ● ●   All colors › │  scroll / expand sheet, swatch names
│           Small Medium Large   │  size via three samples
└────────────────────────────────┘
```

Undo/redo/Done may wrap to a second row or accessible overflow on exceptionally narrow/large-text layouts, but Undo and core action remain immediately reachable. Use native safe areas. No controls floating over paper except optional zoom/guide when explicitly active. Palette is a horizontal list on small phones, with clear continuation affordance and snap; expand All colors as a grid sheet. Swatch row must not intercept canvas input. While Sticker is selected, in every mode, the stickers take the place of the palette; Choose opens all of them by category, and one-color stamps get a Colors button. The paper must not move when tools change. Mode-specific row (Next, Stay in the lines, Pattern, sticker categories) replaces generic unused options; More contains secondary actions.

### Tablet / desktop landscape
```text
┌────────────────────────────────────────────────────────┐
│ ‹  Artwork                 Undo    Redo   Done        │
│ Saved / Family notice only when relevant               │
│ ┌───────────────────────────────────────┐ ┌─────────┐ │
│ │                                       │ │ Tools   │ │
│ │              ART / PAPER              │ │ Colors  │ │
│ │                                       │ │ Sizes   │ │
│ │                                       │ │ Options │ │
│ └───────────────────────────────────────┘ └─────────┘ │
└────────────────────────────────────────────────────────┘
```

Rail on right default, left via setting; sheet on portrait/small sizes. Wide threshold ~760 logical units and available height; switch based on measured available space, not device labels. Lessons use reference area near toolbar, collapsible. Large text can fall back to bottom sheet; scroll settings/menus not art. If controls exceed height in phone landscape, switch to compact rail; canvas remains drawable and accessible. Preserve artwork and fit transform on orientation changes without replaying or committing a ghost stroke.

## Little Hands

- Per-player setting, reachable on main menu settings and editor More. It is not an age restriction, and turning it off does not alter artwork or rewards. Every destination stays visible. Controls minimum 60×60 dp/points where practical, swatch hit areas 56+; less text and large icon + spoken label. Hide custom color/rotation/detail under More, retain easy undo and Done. Core menu two/fewer rows depending device; scroll freely. First page controls Brush, Eraser, Fill (where available), Sticker, More. Larger brushes/defaults, first ten bright colors plus white/black prominently, access all colors via one sheet. Avoid tiny controls and no multi-tap tutorial.
- Enable Stay in the lines default on for new coloring pages, trace helper default for new lessons, show simple lessons first, large sticker selected. Do not force these settings into existing artwork on layout toggle. Mirror presets remain reachable. A child can tap and scribble directly.
- Standard layout already uses 48 logical-unit targets with 8-unit spacing where possible; accessible equivalents 44 iOS/48 Android. No precision-required destructive gestures. Confirm reset/trash, clear descriptive scope. System back always attempts durable save, not deletion.

## Input/canvas accessibility

- Native semantic descriptions, role and selected/disabled state; e.g. “Blue, selected,” “Undo last mark,” “Step two of four,” “Stay in the lines, on.” Tool icons plus labels, no color-only state. Automation IDs (fixed semantic names) for tests. Logical focus order: back/title/status/action, mode settings, tools, canvas, palette. Keep focus on selected tool after changes. Toasts/status spoken only on meaningful change, not every brush sample. Screen readers do not read every pixel; expose art description, named region fill, sticker position controls and fit/zoom buttons in More. Document spatial limitations, test VoiceOver, TalkBack and Narrator, not just automation names.
- Touch: single pointer begins stroke; tap creates visible dot; continuous sampled movement draws; two-pointer pinch/pan transforms view only. On second pointer before commit, cancel uncommitted stroke/placement (restore preview), start navigation; when one lifts, wait all pointers released before next draw; no ghost line. Dedicated Hand/Pan option in More is an alternative. Pinch anchored at midpoint; 1–4× fit zoom; clamp panning so at least 20% paper (or 48 logical units when larger) remains visible along each axis; Fit paper reset. Outside-art touch cannot start a mark; crossing boundary clips. Touch-up inside semantics for buttons/placements; physical touch cancel reverts preview, except explicit lifecycle save rule in SAVES.md.
- Stylus optional, no pressure dependency, finger/mouse supported. Pressure not needed in v1 (constant size). Ignore stray palm contacts when a platform reliably marks palm; otherwise use deterministic second-pointer behavior. Mouse left draw/tap; wheel zoom centered at pointer, space+drag or middle-button pan; keyboard Undo Ctrl/Cmd+Z, Redo Ctrl/Cmd+Shift+Z (also Ctrl+Y on Windows); Escape cancels preview/sheet. Export Ctrl/Cmd+Shift+S optional only when accessible UI equivalent exists. Avoid intercepting text fields, system gestures or screen reader controls.
- Focus visible, contrast AA normal text 4.5:1 / large 3:1 / meaningful controls 3:1; validate actual colors, not guessed certification. Large fonts reflow, avoid hard text heights. Reduced motion removes celebratory movement and animated transitions; never flashing. All modes work without audio/haptics. Dark/light UI changes do not modify art. Test safe area/notch, dynamic type, rotation, desktop resize, right/left toolbar.
