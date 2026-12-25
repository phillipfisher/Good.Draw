# Good Draw

**Make something wonderful.** Good Draw is an offline, completely free art playground for the whole family. It is a Good Games title, not a professional editor and not a color-by-number game.

**Status:** playable, not released. The complete game runs on an Android emulator and on Windows; iOS builds are made by GitHub Actions; see [appstore/README.md](appstore/README.md). See [STATUS.md](docs/STATUS.md) for what was and was not tested.

<img src="docs/screenshots/menu.png" width="200" alt="Main menu"> <img src="docs/screenshots/coloring-book.png" width="200" alt="Coloring a bee"> <img src="docs/screenshots/mirror-magic.png" width="200" alt="Mirror drawing"> <img src="docs/screenshots/gallery.png" width="200" alt="Gallery">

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

## Build and run

You need the .NET SDK in [global.json](global.json) and, for the app, the MAUI workload.

```
dotnet test --solution Good.Draw.slnx -c Release
dotnet run -c Release --project eng/Good.Draw.Authoring -- check
dotnet build src/Good.Draw.App -f net11.0-android
dotnet build src/Good.Draw.App -f net11.0-windows10.0.19041.0 -r win-x64
```

On Windows, set `GOODFAMILY_TEST_STORE` to an empty folder first, or the app uses your real Good Family players. Only Debug builds read it; Release builds always use the real store. All art is drawn by code in `eng/Good.Draw.Authoring`; its `build` command regenerates the bundled files.

## Specifications (implementation agent)

1. Read [AGENTS.md](AGENTS.md) and [CLAUDE.md](CLAUDE.md).
2. Read [START-CLAUDE.md](START-CLAUDE.md) for the exact implementation brief and phased workflow.
3. Read [reference lock and dependency gates](docs/REFERENCES.md), [product brief](docs/PRODUCT.md) and [mode rules](docs/MODES.md).
4. Follow [UX and accessibility](docs/UX.md), [technical architecture](docs/ARCHITECTURE.md), [artwork format and recovery](docs/SAVES.md), [Good Family integration](docs/FAMILY.md) and [content specification](docs/CONTENT.md).
5. Use the [starter content catalog](content/starter-content.json) and [art references](design/README.md). Create production assets before claiming a content-complete build.
6. Execute [implementation plan](docs/IMPLEMENTATION.md), [acceptance tests](docs/ACCEPTANCE.md), and [release gate](docs/RELEASE.md). Update [STATUS.md](docs/STATUS.md) with actual evidence.

The App Store checklist and privacy design are in [appstore/LISTING.md](appstore/LISTING.md) and [docs/PRIVACY.md](docs/PRIVACY.md). Decisions delegated for this game, and things still requiring external authorization, are in [docs/DECISIONS.md](docs/DECISIONS.md).

Good games. No ads. No strings attached.
