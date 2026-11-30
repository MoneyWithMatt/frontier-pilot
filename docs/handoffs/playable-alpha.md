# Handoff: playable-alpha

## Completion continuation — 2026-11-30

Matt explicitly requested completing the existing PR11. Baseline `c963a9f` was inspected, fetched and matched remote; PR11 remains draft/unmerged. First continuation checkpoint `b4b0a3e` adds company/airline treasuries, capital, company purchases, services over existing cargo/passenger demand, independent physical passengers and observation contracts, staged airfield construction and global declared airports. Subsequent work reuses cancellation/recovery from `0f1587e`, `4d1f64f`, `06765d0` and the safe fuel recheck from the existing cancellation branch. Other branches left untouched; no main merge or simulator action.

Current continuation adds economy schema19 (retains branch schema17/18 cargo cancellation/recovery and refresh receipts), safe zero-opening company migration for old camps, finite company-funded passenger requests, airline gross allocation/pilot expenses, construction ground/air orders and phased expansion, 10% configurable Safari tips, independent mission recovery/cancellation and new UI. The comprehensive `CompleteAlphaJourneyTests` scenario passes through actual career creation, wages, market, synthetic physical cargo/passenger readback, surveyed/saved builder site, personally flown partial material delivery, ground delivery, resource company import, funded airline passenger service and save reopen. Rental counter itself is a synthetic observed-time fixture, not a native-time qualification claim.

Local Release checkpoints `.ci-output-alpha-complete-04`:1011/0/0, zero warnings/errors. Extra cancellation/guard case and UI input-safety changes follow; `-05` is the current full check. Focused enterprise/cargo74/0/0 and airport-policy70/0/0. Earlier failures retained: newly implemented Safari tips changed expected cash; imported recovery needed its existing fuel recheck/fixture; schema assertion now follows current schema; advisory-airport tests updated for Matt's explicit policy while missing/moved/ambiguous coordinate refusal, binding, station, payload and proof assertions remain. No skips. New company/construction/passenger WPF smoke built but not run locally; hosted execution required.

Exact next work: finish hosted WPF/package verification on continuation, inspect screenshots/receipts and download/hash candidate; update player/acceptance/manual-test docs, preserve versioned candidate as an unpublished draft release asset if API permits. No local new executable, MSFS, scenery installation or personal-save changes authorized by general development scope. Full simulated acceptance is separate from live playtesting; do not claim the latter. Original `.local-evidence/` remains untracked and preserved.

The historical checkpoint below remains as prior evidence; this continuation supersedes its implementation backlog.

- Approved specification: `docs/specs/playable-alpha.md`, Matt's 2026-11-30 implementation request (full scope remains authoritative).
- Branch / PR: `codex/playable-alpha`, draft https://github.com/MoneyWithMatt/frontier-pilot/pull/11 .
- Last implementation/validation commit: `1c374cbeee97f29ce5e98d338a9ad2b3ce8c8f0c`, clean hosted merge `d155a20679e043e53185b8efb90f595300fd9ae4`.
- Uncommitted/local-only changes: final evidence/documentation checkpoint only before its commit. Original `.local-evidence/` preserved, never staged; downloads remain ignored under `.ci-output-alpha-api/`.
- Status: in progress; partial implementation, full milestone not achieved.

## Completed work
Read architecture/testing/roadmap, relevant domain source and open PRs. Isolated branch preserves combined #3/#6/#7/#8/#10 work. Implemented market, purchase/rental/access/billing, freelance cargo/demand integration, capacity/compensation guards and existing funded operation self-delivery. See `docs/playable-alpha-acceptance.md` and player guide.

## Remaining work
Continue the prioritized missing full-milestone work in acceptance report (generic companies/airlines, freelance passenger/specialist jobs, financed construction, unified production-path acceptance/live qualification). Hosted verification of this implemented slice is complete.

## Tests and evidence
Local full Release `.ci-output-alpha-04`: 977 passed / 0 failed / 0 skipped, zero warnings/errors. Focused `-05`: 7/0/0. Dirty source at `d5d4f23`. Exact commands and preserved failures in acceptance report. New WPF smoke not executed locally; use hosted Windows. No new live MSFS acceptance, installation, payload/fault/position control or personal-save mutation.

Follow-up focused `-07` on `602b4db` plus dirty source: 9/0/0 including cross-process duplicate acquisition, persisted fleet-counter billing/refund and cross-career Offshore-source cargo accepted from Missionary. `-06` retained a fixture lookup failure (looked for category text inside the company's brand); corrected to stable source ID.

Final runtime [run114](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390890994) PASSED: SDK8.0.424, 979/0/0, zero build warnings/errors, nine verification guards, both WPF programs including actual market/acquire/return/navigation controls, CLI historical review and packaging/uploads. Clean regression/smoke/package receipts and TRX independently inspected. Screenshot review completed: legible wrapped agreement/guidance, selected rental row, locked/unlocked navigation, empty-state guidance. Synthetic smoke uses a $100 deposit fixture; production remains $600.

[Development artifact15364455219](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390890994/artifacts/15364455219): ZIP `0b3feb46ace0e2cdc6dcc5740f4efca4971286dd95f3db3707224e22d34f67de`, executable `99e809fd18dcec63230d1f6bc6a8c56f1572e3cbdcff0c0d274d82fcd5a145c4`. Downloaded ZIP hash and all11internal file hashes matched, without execution. Diagnostics15364170792 ZIP `1629b2f381a277aa35801e99b67a31a774e3de96dcd304fdf8c6d4f545980184` also matched. Expires2026-12-07. Manifest identifies tested merge, not branch head. No local install or distribution replacement.

GitHub connector PR write returned 403; existing local Git authentication successfully created PR11 through `.ci-output-alpha-api/github.ps1` (ignored, no credentials logged). Reuse PR11; do not create another PR.

## Blockers and human input

Run112 failed existing employer Fleet WPF assertion after977/0/0 and nine guards: overview lacked literal `Company property`. Diagnostics downloaded/hash-matched and inspected; employer label restored. Run113 was superseded/cancelled. Run114 resolves the failure without weakening any assertion.
No routine product decision required. Exact new executable/live scenario permission remains separate from requested hosted build; do not run new published artifacts locally. Do not merge without approval. Existing unverified simulator capabilities stay gated and do not block independent source work.

## Exact next steps
1. Inspect current Git/PR11 and any evidence-only checkpoint CI before resuming. Reuse this branch/PR; don't recreate external actions or rerun passed runtime checks blindly.
2. Implement the remaining full milestone, starting with generic owned-company/airline state and funded transport demand through the existing lifecycle. Retain the implemented cargo/prospecting path and all safety boundaries.
3. Complete the unified production-path acceptance and later separately approved live aircraft/time/payload/scenery scenarios. Do not advertise the full alpha as complete on this partial path.

Hosted run117 (d16cf60) passed1014 regression/guards/LoadingWpfSmoke but SiteUiSmoke preserved an existing pending-plan control-lock failure after cancellation integration. The cancellation branch had moved per-action guards to individual cargo buttons. Restored a parent pending/busy lock with CanUseCargoActions while retaining active-leg cancellation and the stronger separate CanEditCargo rules. No assertion removed/weakened. Also corrected observation fee display, context-sensitive instructions and independent personnel-tab binding before final candidate verification.
