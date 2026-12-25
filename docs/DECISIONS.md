# Decision register

Phillip asked for a fully fleshed-out Good.Draw, delegated in-game product decisions, and clarified that this assignment is **Claude handoff only**. The following are design defaults/requirements for implementation, not a claim Phillip separately selected each option.

| Decision | Rationale |
|---|---|
| Five distinct creative modes + Gallery, all available | Variety without separate apps; easy for toddler and engaging adult. |
| Simple toolbar, expandable choices, optional Little Hands | No age gate/professional complexity; accommodates small fingers and adults. |
| All content bundled; 24 coloring, 12 lessons, 40 stickers, 8 scenes + blank, 7 presets | Substantial first version without remote content pipeline. |
| Draw under immutable ink; named regions and optional clipping | Forgiving tap filling independent of correctness; accessible alternate. |
| Lessons visual cumulative, no scoring; optional trace | Encouragement and autonomy. |
| Fixed 1536 max dimension, raster paint + independent base/ink, bounded history | Fast, predictable export and undo without pro-layer editing. |
| Autosave 2s idle / 10s sustained completed actions; flush on interruption | Art is valuable; preserve completed work, acknowledge hard crash bound. |
| Internal versioned zip, local PNG export only, recoverable Trash | Straightforward recovery, no arbitrary import/security burden. |
| Per-profile art, actual Good.Frame/Family, optional earned three frames | Matches ecosystem; no parallel profile or exploitative rewards. |
| Silent launch and v1, no music/effects/haptics | Creative calm, no repetitive sound, respects background media; no empty toggles. |
| English first, iOS/iPad, Android, Windows unpackaged with MAUI and Skia | Match current ecosystem; no promise before tested. |
| Original art, light/dark art-table identity, shared icon candidate as reference | Consistent brand with distinct gameplay. The icon has since been approved in Good.Games 1.8.0 and is used by the app. |
| No photo import/online shares/accounts/AI/professional editor | Privacy and scope, kid-friendly simplicity. OS user-selected PNG export only. |

## External decisions NOT made

No changes to Good.Games, Good.Frame, Good.Family or other repos; shared runtime catalog registration requires separately scoped owner authorization. Store/bundle/app registration, signing/provisioning, package publication, store listing submission, distribution, real support/privacy URLs and any child-category policy gate remain separately verified/authorized. No invented IDs or store links. Good.Draw's existing license is retained. The handoff is ready to use independently of these release gates; Claude should proceed with all unblocked implementation and report genuine external blockers.

Any later deviation from this design: record exact item, reason, consequences, test, whether reversible, and reference version; ask only if fundamental product/irreversible or outside repo scope.
