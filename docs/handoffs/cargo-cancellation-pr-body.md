## Summary
Pilots can return cargo at origin or cancel an ordinary cargo job without penalty during playtesting. Loaded cancellation requires verified physical unloading. When MSFS resets a committed cargo load, the same Load Manager now shows a recovery preview and restores its saved station targets through outside confirmation → cockpit apply → retained readback. Fuel, unrelated payload, jobs, inventory and pay remain protected.

## Specification
[Cancellation](docs/cargo-cancellation.md), [saved-cargo recovery](docs/specs/cargo-manifest-recovery.md). Stacked on the existing Namibia/Career Hub/loading/passenger/fleet development; do not merge dependencies or master automatically.

## Test results
Clean implementation **06765d0f5f0fd8860e3b227288ca47dada5c598c**, SDK 8.0.424. Local `scripts/Invoke-Verification.ps1 -Stage BuildTest` in .ci-output-cargo-recovery-02: 1,054 passed / 0 failed / 0 skipped, Release build 0 warnings/errors. [Hosted Windows CI](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/45149958903): 1,054/0/0, 241 SiteUiSmoke assertions, 7 LoadingWpfSmoke assertions, verification guards, synthetic historical CLI review and Windows packaging passed. Inspected cargo-recovery-preview.png; synthetic WPF is not live acceptance. Initial fixture failure and fix are retained in the handoff and untracked run-01 logs.

## Persistence / migrations
Economy schema 18 adds optional restoration intent/receipt flags after schema 17 cancellation metadata. Existing jobs, stock, money, cargo ownership and historical flight evidence remain intact through versioned migration. Recovery retains unfinished legs as aborted and creates no flight proof or wages. New production code has not been run against personal saves.

## Simulator verification and limitations
Live MSFS readback detected saved 25 kg versus observed zero and blocked handling. No successful live recovery/unload/cancellation is claimed. Recovery is explicit and limited to the last committed stop, recorded airframe/layout and owned station weights equal to the saved unrelated baseline or full target. Ambiguous manual payload is preserved/refused. New exact-build execution approval remains required. Mixed carriage, passenger cancellation and player-company contract cancellation remain unavailable.

## Development artifact
[Windows artifact 14806560643](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/45149958903/artifacts/14806560643), exact 06765d0; all 11 bundled checksums verified. EXE SHA256: 1265FAA9FF537E75652B480BA7C5BE5641272BD20B7B76594829A9B4B3BEF0FE. Existing installed 4d1f64f build remains unchanged. Scoped PR creation returned 403 Resource not accessible by integration; this committed description is prepared for draft creation when permission is available.

## Short playtesting checklist
- [ ] Recover reset cargo through the production Load Manager; verify retained station mass and unchanged fuel, stock and pay.
- [ ] Return one consignment at origin and keep the accepted job and unrelated cargo.
- [ ] Cancel the returned job; confirm stock release with no penalty/pay.
- [ ] Cancel loaded cargo through outside confirmation and cockpit apply.
- [ ] Restart/retry partial writes without duplicate mass removal, stock release or payment.
- [ ] Separately approved remote cancellation: abandon only unloaded cargo, without destination credit.
