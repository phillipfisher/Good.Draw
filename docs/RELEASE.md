# Release gate and report template

No publication authorized. Current evidence and open gates are in [STATUS.md](STATUS.md). This checklist complements Good.Games RELEASE-CHECKLIST.md pinned in REFERENCES.md. Mark Pass / Fail / Not applicable (reason) / Not tested with observed command, device, log and commit.

- [ ] Full gameplay scope, all six destinations, all tools, starter catalog actual assets validated.
- [ ] Free download/use, no ads/IAP/subscriptions/accounts/analytics; offline launch/play and no unnecessary permissions.
- [ ] Durable versioned saves, interruption, Trash, corruption/recovery, export, migrations, per-profile isolation, no loss of unrestricted data; no background painting.
- [ ] Good.Frame real package/version lock; actual shared Family profile/limits/PINs, catalog entry and refresh, no bypass, frame presentation and earned persistence. Verify signed iOS App Group/Android key compatibility and Windows unpackaged.
- [ ] All automated core/render/storage/content/negative tests green; platform builds and device matrix recorded.
- [ ] Real responsive screens and accessibility review (VoiceOver/TalkBack/Narrator, text, contrast, touch, orientation, reduced motion); actual performance evidence.
- [ ] Original asset rights and provenance, approved icon adopted (done, Good.Games 1.8.0), generated platform icon visually checked incl. masks and sizes.
- [ ] Actual registered bundle/package IDs and store title verified; owner-approved signing/config, no secrets. Current official policy, age/children's requirements, external share/link strategy, privacy manifest/declarations and real support/privacy URLs verified.
- [ ] Genuine screenshots/video from tested build, not mockups; truthful copy; source/license acknowledgments verified. Separate listing-only update from binary distribution where appropriate.
- [ ] Explicit owner authorization for TestFlight/internal track, upload/submission, production distribution or package publishing. No implicit approval from design request.
- [ ] After actual live release, propose authorized Good.Frame/Good.Games status update with verified store links; do not edit other repos automatically.

## Report template
Date/version/build number:
Target repo commit:
Reference version/SHA, Frame/Family SHA/package hashes:
Actual scope/decisions/deviations:
Owner release authorization: No (unless separate explicit approval).

| Check | Command / device and OS | Result | Evidence / known gap |
|---|---|---|---|
| Portable tests | | Not tested | |
| Rendering/content validation & actual counts | | Not tested | |
| Platform build/install & play | | Not tested | |
| Gallery / saves / recovery / offline | | Not tested | |
| Good Family signed interoperability / catalog | | Not tested | |
| Accessibility / layout / memory / latency | | Not tested | |
| Store assets / rights / ID / signing / privacy | | Not tested | |

External gates and recommended owner actions:
Known limitations:
Actual status: Design / Implementation / Verified preview / Internal upload / Submitted / Approved / Live (choose only observed state).
