# App Store releases

Three actions, started by hand from `main`, follow the [Good Games standard](https://github.com/phillipfisher/Good.Games/blob/c2b3e1bd7c2ed67c39a999ec02b15be7582741e2/docs/APPLE-WORKFLOWS.md). None of them submits for review or releases the app.

| Action | What it does | Changes at Apple |
|---|---|---|
| iOS TestFlight | Tests, builds, signs, checks and uploads `main` | Only with **confirm_upload** ticked; otherwise it does nothing |
| Screenshot Maker | Draws in the real app on a new iPhone and 13-inch iPad simulator | None |
| Apple App Store Connect Metadata Upload | Compares [listing.json](listing.json) with the draft at Apple | Only with **apply_changes** ticked |

```powershell
gh workflow run ios-testflight.yml -f confirm_upload=true
gh workflow run ios-screenshots.yml
gh workflow run app-store-metadata.yml -f version=1.0 -f apply_changes=false -f upload_screenshots=false
```

## Version
The version is `ApplicationDisplayVersion` in the app project. `listing.json` must have the same one, written exactly as at Apple (`1.0`, not `1.0.0`). Build numbers come from the run number and always exceed the builds Apple already has.

## Screenshots
1. Run Screenshot Maker and download both artifacts.
2. Look at every image in `store/`.
3. Copy the approved ones into `appstore/assets`, then commit:

```powershell
python .github/scripts/good-games/promote_screenshots.py RUN_ID IPHONE_FOLDER IPAD_FOLDER
```

4. Run the metadata action with both boxes ticked.

`assets/provenance.json` records the source commit, version, run and hash of each image. A changed or outdated image is refused. If Apple already shows other screenshots, the action stops; remove those in App Store Connect first.

## Scripts
The adapters are in [.github/scripts/good-games](../.github/scripts/good-games). `bash .github/scripts/good-games/app-store-metadata-validate.sh` runs their tests without Apple credentials; the Tests workflow does the same on every push.

## Still by hand
See the checklist in [LISTING.md](LISTING.md).
