# Good Draw

**Make something wonderful.** Good Draw is an offline, completely free art playground for the whole family. It is a Good Games title, not a professional editor and not a color-by-number game.

**Repository status:** Design and Claude Code implementation handoff, 2026-12-24. No app, binaries, runtime code or platform validation exists here yet. Phillip delegated the game-design decisions and requested this handoff only. The existing AGPL-3.0 license and repository history are retained.

## The experience

| Destination | What you can do |
|---|---|
| Free Draw | Pick a paper, a color and a playful brush. Draw whatever you like. |
| Coloring Book | Choose an original picture, tap to fill or paint inside (or outside) the lines. |
| Learn to Draw | Follow gentle visual steps, trace if you want, or draw completely independently. |
| Mirror Magic | Discover beautiful reflections and rotational patterns with one stroke. |
| Stamps & Stickers | Build little scenes with illustrated stickers, stamps and your own marks. |
| My Gallery | Save automatically, revisit, duplicate, finish and export your own artwork. |

There is no score, timer, failure, energy, required tutorial, violence, competitive ranking, daily obligation, ads, account, purchase, or subscription. Rewards are optional, permanent, cosmetic avatar frames only. Everything needed to play ships with the app.

## Start here (implementation agent)

1. Read [AGENTS.md](AGENTS.md) and [CLAUDE.md](CLAUDE.md).
2. Read [START-CLAUDE.md](START-CLAUDE.md) for the exact implementation brief and phased workflow.
3. Read [reference lock and dependency gates](docs/REFERENCES.md), [product brief](docs/PRODUCT.md) and [mode rules](docs/MODES.md).
4. Follow [UX and accessibility](docs/UX.md), [technical architecture](docs/ARCHITECTURE.md), [artwork format and recovery](docs/SAVES.md), [Good Family integration](docs/FAMILY.md) and [content specification](docs/CONTENT.md).
5. Use the [starter content catalog](content/starter-content.json) and [art references](design/README.md). Create production assets before claiming a content-complete build.
6. Execute [implementation plan](docs/IMPLEMENTATION.md), [acceptance tests](docs/ACCEPTANCE.md), and [release gate](docs/RELEASE.md). Update [STATUS.md](docs/STATUS.md) with actual evidence.

Draft marketing and privacy requirements are in [appstore/LISTING.md](appstore/LISTING.md) and [docs/PRIVACY.md](docs/PRIVACY.md). Decisions delegated for this game, and things still requiring external authorization, are in [docs/DECISIONS.md](docs/DECISIONS.md).

Good games. No ads. No strings attached.
