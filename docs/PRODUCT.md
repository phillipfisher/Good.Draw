# Good Draw — product brief

**Status:** v1 design decided by delegated authority from Phillip Fisher, 2026-12-24; implementation has not begun. Reference [REFERENCES.md](REFERENCES.md). Product identity: Good Draw, portfolio ID `good-draw` (runtime roster registration pending). Target repo https://github.com/phillipfisher/Good.Draw.

## Vision

A box of crayons, a coloring book, a friendly drawing teacher and a pile of stickers, all in one little game. A two-year-old can make a beautiful mark within seconds and never be told they did something wrong. A grown-up can spend an hour making a pattern, illustrating a scene, or shading a coloring page. It is deliberately not an image editor or a competence test. No required reading or precise timing to begin.

Design pillars:
- **Immediate joy:** one obvious tap starts a blank drawing; large colorful illustrations communicate each destination. No initial tutorial or permission prompts.
- **Creative freedom:** any color, no wrong answer, no grading, no compulsory completion. Every tool and activity available from launch.
- **Forgiving interaction:** undo, redo, eraser, optional stay-inside coloring, reliable interruption handling. Preserve work before prompting for anything.
- **Calm variety:** six activities feel different but use familiar tools; tactile, visual feedback rather than rewards for repeatedly opening the app.
- **Family trust:** all content bundled, local, original and suitable for children and adults; no monetization, tracking or social connection. Profile and policy management exclusively Good Family.

## Destinations and loop

1. Shared shell opens permitted remembered player or shows eligible picker as per Family rules.
2. Main menu offers Free Draw (primary), Coloring Book, Learn to Draw, Mirror Magic, Stamps & Stickers, My Gallery; Continue appears only for an existing unfinished artwork and never replaces a destination.
3. Choose a template, lesson, symmetry pattern or scene where applicable; a single tap opens the workspace. First Free Draw immediately opens default square white paper. No blank-creation ceremony.
4. Pick color/tool and create. Each completed action is undoable; no time pressure. Autosave locally, with visible nonintrusive save status. Done optionally marks artwork finished; simply leaving retains it as in-progress.
5. Return to menu or gallery. Reopen, duplicate, export PNG, or start something fresh. A finished artwork remains editable and retains its first-finished achievement receipt; editing does not create another reward.

## v1 scope

- Five creative modes plus gallery (all distinct and fully usable). Starter minimum: 24 coloring pages (8 simple, 8 classic, 8 detailed), 12 lessons (4 each of 3 complexity levels), 8 original scenes + blank scene, 40 original stamps, 7 symmetry presets. See content catalog.
- Brush, Crayon, Marker, Pencil, Rainbow, Eraser, Fill and Sticker as appropriate; 3 visual sizes, 20 named swatches, custom colors and 8 recent colors in expanded palette. No hundreds of controls.
- Paper: square default, tall, wide; white, cream, pale blue, pale pink and black (free draw; limited to intended mode). Canvas actual art dimensions independent of device orientation.
- Little Hands optional, one tap from settings/menu, per player, generous targets and simplified tools; defaults off, but standard is already toddler-friendly. No age question, no infantilizing label. More tools never become locked.
- 3 optional permanent avatar frames for gentle milestones. No points, stars, streaks, challenges, notifications, ranked gallery, near-miss incentives or locked art. No daily objective or forced celebration.
- My Gallery private to active profile: thumbnails, date, user rename (optional), open, duplicate, Done, export, recoverable Trash, explicit permanent delete. Default title from mode/template. No mandatory naming.
- Offline original art; no content network service or downloads in v1. No remote AI (including AI art generator), photo import, general image editor, camera, user-generated public gallery, messaging, accounts, social or cloud syncing, online sharing workflow, professional vector layers/brush editor, filters, masks UI, animation/video, pixel-by-number or paid pack.
- English first, localized strings/resources ready. Native accessibility, readable controls, left/right-handed toolbar on wide displays, settings-based motion preference. Artwork freehand itself is spatial, so offer non-gesture interactions for template selection, color regions and stickers where practical; never claim full accessibility without testing.
- Silence by default and in v1: no soundtrack, sound effects or haptics; no pointless toggles for absent capabilities. Visual feedback only. Audio may be separately commissioned later if useful; never disrupt background media.

## Non-goals

No design contest, lesson scoring, perfect tracing, pressure-only tool, advanced layers, selection/lasso, blend layers, text editing, import arbitrary editable projects or multiuser drawing. Keep the common canvas fast, not a general-purpose graphics framework.

## Success criteria

A toddler can launch, create colorful marks, undo an accident and return safely without reading. An adult can make a detailed drawing, pattern, or coloring scene without feeling blocked by artificial limits. An interrupted session returns intact and resumes under the right profile. The game never asks for payment, ads, sign-in or network. A release must pass the complete [acceptance matrix](ACCEPTANCE.md); this document alone establishes no implementation, device, or store readiness.
