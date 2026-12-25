# Portfolio reference and build baseline

Observed on 2026-12-24 while preparing the design. These are source **commit SHAs** from the default branches, not mutable runtime dependencies. Refresh at the beginning of each new implementation task, pin during that task, report conflicts; do not silently update mid-task.

| Repository | Commit | Version / role |
|---|---|---|
| [Good.Games](https://github.com/phillipfisher/Good.Games/tree/34ac672aa7b868c189bfe1b737b92af9850ba011) | `34ac672aa7b868c189bfe1b737b92af9850ba011` | 1.0.0, product/brand/portfolio reference |
| [Good.Frame](https://github.com/phillipfisher/Good.Frame/tree/2f61f638e66a8e4bbbbdfe72276a991fe6fa406a) | `2f61f638e66a8e4bbbbdfe72276a991fe6fa406a` | 0.1.0-preview.1, package not publicly published; runtime roster rev 1 |
| [Good.Family](https://github.com/phillipfisher/Good.Family/tree/3caf60a833ccf658af8ab3b4313c099dc76c3818) | `3caf60a833ccf658af8ab3b4313c099dc76c3818` | 0.1.0-preview.1, package not publicly published |
| [GoodPixel](https://github.com/phillipfisher/GoodPixel/tree/7bace635367d54c20324adad34fe34c5a1a96c86) | `7bace635367d54c20324adad34fe34c5a1a96c86` | observed compatible Skia/MAUI baseline |
| **In use since 2026-12-25** | Good.Frame `b15d4d1eb96bd12e53fe8b7fe9dbbcc52ae705f0`, Good.Family `d45deec868ee999091c69a3e3fbc90184ba8603e` | 0.1.0-preview.4 packages, see [packages](../packages/README.md); Good.Games 1.8.1 `f7664da` for the Apple standard |
| Good.Draw | `d1dfdd6c2f53104b93d80fec3eb672350c22eb8a` | pre-handoff scaffold, .gitignore and AGPL-3.0 LICENSE only |

## Required reading

- Good.Games: AGENTS.md, CLAUDE.md, VERSION, docs/PRODUCT-CHARTER.md, DEVELOPMENT.md, UI-STANDARDS.md, ACCESSIBILITY.md, BRAND.md, GAME-BRIEFS.md, CONTENT-STANDARDS.md, FAMILY-INTEGRATION.md, CATALOG.md, FEEDBACK.md, PRIVACY.md, PUBLISHING.md, RELEASE-CHECKLIST.md, CHANGE-MANAGEMENT.md, ROADMAP.md; catalog/games.json and candidate icon docs. Use the pinned revision.
- Good.Frame: docs/QUICKSTART.md, FRAMEWORK.md, FAMILY-INTEGRATION.md, CATALOG.md and STATUS.md; catalog/games.json and schema, permanent-ids.txt, global.json, Directory.Packages.props, samples/Sample.props and samples/Shared/SampleGame.cs, src/Good.Frame/IGoodGame.cs, GoodFrameServices.cs, GoodFrameShell.cs, Controls/PlayerBadge.cs and FamilyNotices.cs, Players/PlayerFolders.cs, Frames/*.cs. Use actual APIs.
- Good.Family: docs/REQUIREMENTS.md, CLIENT-CONTRACT.md, ARCHITECTURE.md, PLAYTIME.md, STATUS.md; src/Good.Family.Client/Session/Contracts.cs and FamilyClient.cs.
- GoodPixel: global.json, Directory.Packages.props and app project as a known compatible MAUI/Skia baseline. Read at an immutable commit when implementing.

## Baseline to validate before scaffolding

Snapshot from the observed project files: SDK 11.0.101 (latestFeature roll-forward), MAUI Controls 11.0.20, Good.Frame [0.1.0-preview.1], Good.Family.Client [0.1.0-preview.1] transitively, SkiaSharp and SkiaSharp.Views.Maui.Controls 4.159.0 (matching GoodPixel), native Linux test dependency SkiaSharp.NativeAssets.Linux.NoDependencies 4.159.0, xunit.v3 4.0.4 and Microsoft.Testing.Platform runner. Use central package versions and verify workloads/restores rather than floating to newest or downgrading without compatibility evidence.

Target net11.0 portable core; platform TFMs net11.0-android, net11.0-ios, net11.0-windows10.0.19041.0, conditional targets by build OS. Minimum iOS 15, Android API 26, Windows 10 1809 (10.0.17763.0, unpackaged). iPadOS via iOS. No Mac Catalyst or web requirement in v1. No platform availability claim before testing.

Package feed: Good.Frame quickstart specifies building Good.Family via eng/pack.sh, then Good.Frame via eng/pack.sh, or obtaining approved good-packages CI artifacts. Copy all four matching nupkg files into a controlled local packages/ feed; pin repo commits, package SHA-256, versions and license provenance; if committed, force-add only reviewed packages excluded by .gitignore. Never reference sibling source paths from distributed projects. Acquire exact package set first; portable tests should not require MAUI workloads. Do not claim packages published.

## External gates

Good.Games registry lists Good Draw (kind creative, planned/scaffold, iOS title **Good Draw: Ad-Free Drawing**; no verified live listing, Android status unverified). It reserves portfolio ID `good-draw`. Good.Frame lists Good Draw since roster rev 2 (`1a6a087`). Apple confirmed bundle ID `com.phillipfisher.gooddraw` as app 6851860094. Android and Windows IDs, signing and store links are unverified; never guess shipping values. The Good Draw icon is approved in Good.Games 1.8.0 (`c2b3e1b`), which also supplies the reusable Apple workflows. No upstream edits are authorized.
