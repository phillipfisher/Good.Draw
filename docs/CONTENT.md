# Starter content and original asset production

The [starter catalog](../content/starter-content.json) is the authoritative **authoring itinerary**, not a runtime-ready pack. Every listing has an original design recipe and stable ID. Implement all entries as actual reviewed assets, with preview and revision. This handoff includes a few authored reference drawings (design/reference-art); they help establish style, not proof of compiled production masks/assets. No external art downloads or assets from specific games. Artwork belongs in Good.Draw, not a new content repo; no runtime downloads v1.

## Minimum launch library

| Group | Count / requirement |
|---|---|
| Coloring pages | 24: 8 Simple, 8 Classic, 8 Detailed. Original black/dark ink, empty fillable regions. |
| Lessons | 12: 4 First Shapes, 4 Fun Shapes, 4 A Little Detail. 3–7 cumulative visual steps each. |
| Stickers | 40: 5 categories × 8 original assets. Transparent PNGs; designated silhouette option uses tint. |
| Scenes | 8 original full square compositions plus Blank. |
| Symmetry | 7 deterministic built-in transform presets with true rendered thumbnails. |
| Frames | 3 transparent square reward frames. |
| Mode cards | 6 distinct simple illustrated visual glyphs and actual accessible labels. |

All shipped on install, categorization local, no locks. No content “coming soon” tiles in first release. A prototype may include smaller subsets explicitly flagged as such during phased implementation.

## Art language

Playful hand-drawn feel, rounded organic forms, gentle imperfect curves, calm negative space; no brand imitation or famous characters. Color pages look good small and large: near-black #303345 ink, clean variable but confident lines, blank white areas. Avoid disconnected ambiguous outlines, tiny holes, accidental overlaps in simple pages, endless ornament, and thin hairlines. Themes: animals, nature, everyday, seasonal, patterns; avoid violence, weapons/hunting, ideological themes, gore, mature images, gambling and stereotypes. Holiday imagery ordinary and nondivisive. Adult interest through pattern complexity and graceful botanical designs rather than mature content.

## Coloring authoring requirements

- Square source art at 1536×1536 logical pixels; retain editable vector or layered source and generate transparent anti-aliased line-art PNG, binary region ID PNG (true RGB, no antialias/color-correction), labeled regions metadata and real thumbnail. Distinct fillable regions inclusive of visible background, boundaries ID 0. Anti-aliased display strokes separate from ID masks; use region coverage with ink top overlay and test seams/gaps at full size. Do not attempt floodfill from anti-aliased outline at runtime to infer content. Build-time artist explicit masks/closed paths or deterministic validated generation. No visible gaps or uncovered paper halos between adjacent filled areas beyond intentional ink. For safe-paint clipping, choose region at gesture start, clip brush coverage to mask. Region map can extend under visible ink to cover AA edges, but ensure ambiguous ink taps ignored: derive tap guard from line alpha (e.g. >=128 or ID 0). Accessible region picker bypasses geometry and uses ID directly.
- Simple: 4–12 purposeful broad regions, bold stroke ~14–22 px, minimum main region width ~80 px, no intricate background. Classic: 12–28 regions, stroke 9–15 px, moderate shapes with background elements. Detailed: 28–90 regions, stroke 5–10 px, readable at zoom, pattern groups. Counts are target ranges (visible background counted; metadata actual). Keep every intended region meaningful, test centroid and narrow areas; no accidental islands unless intentional labeled group sharing same ID.
- Each page preview from actual line PNG, no misleading sample fill. Automated validation: ID uniqueness, size, nonzero count and expected labels, no unlabelled IDs, nonzero IDs cover regions, valid area thresholds and connectedness (explicitly document intentional mirrored/grouped islands), color fill all labels with varied hues and inspect composite at 100%, small preview and zoom. Render a test fill adjacent regions, verify no cross-region bleed and line intact. Examine simple pages with child-sized tap targets; allow accessible named region control when tiny.

## Lesson authoring

- Square frame, generous margins. Recipe steps specify cumulative additions (3–7), instruction short plain English, original guide paths. Implement as a bounded JSON data schema: schemaVersion 1, lesson ID/revision, title/label keys, square viewbox 1536, ordered steps containing short prompt and ordered operations. Primitive allowlist: move, line, quadratic/cubic curve, closed path, ellipse, circle, rounded rect, stroke/fill using fixed preview styles; no URLs, text injection, SVG scripts, remote images, arbitrary code. Validate finite coordinates within bounded canvas, <=512 operations per lesson, 256 KiB JSON, <=7 steps. Build guide independently from user's paint.
- Reference shows cumulative guide in full color example at end only if color conceptually useful; step guides neutral dashed/light blue with current addition emphasized visually and spoken prompt. Trace overlay guides don't affect art. Next/Previous never validates user marks. Validate every step adds discernible geometry, final preview matches final construction and no clipped subject. Include final thumbnails; visual inspect all steps against recipe. No tutorial tests or score.

## Stamps and scenes

- Stickers use transparent 512×512 master, consistent rounded silhouette, limited coordinated palette, no pre-baked square background, 24 px padding; no stray semiopaque edge pixels. For designated tintable sticker, generate matching single-color alpha silhouette (stamp) optional beside full-color version; use selected swatch and preserve alpha. Check at 96/180/300 px and on light/dark/scene backgrounds. Do not ship an emoji/font glyph as production art; emoji style varies. Existing OS icons may communicate chrome, not art stamps.
- Scene backgrounds: square 1536 px opaque lossless PNG, low-contrast secondary areas, no text, friendly natural pastel palette, generous blank composition space (roughly 55–70% without dominant subject). Scene shouldn't predetermine an art outcome. Blank scene white. Use authored illustration, not copyrighted photo. Create at least two example composites per scene to check sticker silhouettes legible; no preplaced items mistaken for removable stickers.
- Use actual procedural renderer-generated symmetry previews (not icons suggesting wrong pattern). Frame art 512 square transparent canvas, inner 70% diameter clear (test round and square avatar preview), visible at 56 px, accessible title. No text inside frame.

## Runtime catalog shape (to implement)

Ship one validated bundled catalog JSON, schema version 1, catalog revision 1 initially, entries in stable editorial order; per type stable ID, revision, localized title key + fallback, kind, difficulty/category where applicable, asset paths, dimensions, SHA-256 and byte counts for each runtime file. Keep file paths relative allowlisted under bundled content, no URL/external input. Kind-specific assets:
- coloring: line PNG, ID map PNG, region label JSON, thumbnail
- lesson: guide JSON, final thumbnail
- sticker: colored PNG, optional alpha mask, thumbnail if different
- scene: opaque background PNG, thumbnail
- symmetry: preset ID (matches engine transform), generated thumbnail
- frame: transparent PNG
- mode-card: original small image asset.
Validate unique IDs per kind and global asset path uniqueness except explicit shared asset, all refs exist and match sizes/hashes, allowed media, no unsupported versions or malicious traversal, definite counts, output readable and distinct. No arbitrary content package scripting or HTTP. Save archives embed immutable rendering bases as required by SAVES.md so future app updates cannot change old art. A later content revision adds or replaces catalog assets only intentionally; never reuse retired IDs for other art.

## Production/QA deliverables (Claude)

Store source/provenance (creator/date/tool/reference/rights/derived steps) for every asset; companion generated production export and contact sheet of real output. Optimize PNGs losslessly. Use original own art from authored recipes; if using external model for visual assets, verify authorization/provenance, do not use existing game images as output, don't embed protected or commercial trademarks. Ensure no real family photos. Include automatic validator test fixtures (duplicate ID, missing/malformed asset, region inconsistencies, lesson bad steps, PNG size/alpha/hash, illegal path) and manual output review. No placeholders or duplicated/recolored near-identical assets to hit counts. Keep candidate icon status separate. See design/README.md and design/ASSET-PROVENANCE.md.
