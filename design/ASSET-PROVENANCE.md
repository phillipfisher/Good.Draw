# Asset provenance

Created 2026-12-24 as part of Phillip Fisher's Good.Draw design-only commission. Keep the repository's existing AGPL-3.0 license; no third-party media added. All production rights/asset notices must be reviewed and documented during implementation.

| Asset | Source / creation | Status |
|---|---|---|
| reference-art/busy-bee.svg | Original geometry and scene authored by ChatGPT for Good.Draw; no external references, all vectors | Editable illustrative reference; production region map not supplied |
| reference-art/flower-lesson.svg | Original four cumulative step geometry authored by ChatGPT; no external reference | Editable illustrative lesson board; runtime paths/exports not supplied |
| reference-art/sticker-scene.svg | Original garden and sticker shapes authored by ChatGPT; no external references | Editable composite mood/style reference, not actual runtime scene/stickers |
| reference-art/frames.svg | Original frame direction authored by ChatGPT; no external assets | Reference board; individual transparent runtime assets not supplied |
| brand/appicon.svg, appiconfg.svg, appicon-composite.svg | Exact source from Good.Games commit `34ac672aa7b868c189bfe1b737b92af9850ba011`, `assets/icons/candidates/good-draw/`; candidate foreground and canonical Good Pixel background from portfolio | Owner-approved in Good.Games `c2b3e1b`; used as the app icon |

No music, audio recordings, images of real children, commercial logos, protected character assets, stock photos, copied game layouts/levels, or downloaded external visual media. The content recipe JSON is original authoring direction, not exported artwork. Future production assets record actual creator/tool/date/source/revision/rights, exported asset and preview review; do not assume source art license covers unverified outside inputs.

## Bundled art (2026-12-24)
Everything in `src/Good.Draw.App/Resources/Raw/content` (coloring pages, lessons, stickers, scenes, frames, patterns, mode cards) is original geometry written by Claude as C# in `eng/Good.Draw.Authoring` from the recipes in `content/starter-content.json`. The files are regenerated from that code; no outside images, fonts or traced material were used. The interface icons in `src/Good.Draw.App/Controls/Icons.cs` and the splash were also drawn for this project. The app icon is the family icon from `design/brand`, which Good.Games records as owner-approved on 2026-12-24. Same license as the repository.
