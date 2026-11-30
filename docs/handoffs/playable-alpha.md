# Playable-alpha continuation handoff

## Approved objective and current state

Matt's 2026-11-30 request is to complete the existing `codex/playable-alpha` / draft [PR11](https://github.com/MoneyWithMatt/frontier-pilot/pull/11), not another disconnected slice. Specification: `docs/specs/playable-alpha.md`. No merge/public release, new local executable/MSFS execution, Package Tool, scenery installation or personal-save mutation has been performed/authorized by the general development task. Repository settings unchanged; only GitHub-hosted Windows CI used. No subagents used.

Current runtime checkpoint: `cf410c013559c97f47b41e0c04ac64d953af6e2c`. Latest full local Release `.ci-output-alpha-complete-11`: 1014 passed /0 failed /0 skipped, zero warnings/errors, SDK8.0.424, source2953041 plus the exact UI changes committedcf410c0. Hosted run120 PASSED the full pipeline; final verified artifact/draft-retention receipt is below. Runtime changes after source2953041 only bind company/development selected objects, ignore transient null refresh selections and require visibly rendered names in WPF smoke.

Initial untracked `.local-evidence/` is preserved and must never be staged. Downloads and helper API scripts are ignored under `.ci-output-alpha-api/`; credentials are acquired in memory through git's existing credential helper and never logged. No private saves/configuration, SDK installers or distributions committed.

## Implemented

- Company ledger treasuries/transfers, named airlines/resource companies, existing/global airport bases, company-funded aircraft/fleet access, existing camp safe migration/assignment.
- Airline services allocate existing customer gross and pilot expense atomically. Finite regional requests and explicit company-funded journeys share cargo/passenger lifecycle. Routes create no customers; own-company internal payments conserve total cash.
- Independent physical passengers and observation contracts alongside cargo, no salary overlap. Existing exact identity/profile/payload/readback/tracker guards retained. Active work remains accessible under rental debt; unboarded passengers can cancel safely. Observation rental commitment and employment/freelance monitor separation covered.
- Saved surveyed airfield quotes/funding, partial air/ground materials, timed ground arrival, stock consumption, completed-plan compilation gate and subsequent phases. Existing saved airports grandfathered. Global declaration adds no demand or live qualification.
- Safari10% once-only configurable tips. Existing wages/market values remain configurable. Production and prospecting retained.
- Production-service integrated career-to-enterprise acceptance with physical synthetic cargo/passengers, builder survey/save, flown partial construction supply, resource import, funded airline service and reopen. New company/construction/independent passenger WPF control checks/screenshots.

## Baseline and branch reuse

Inspected current PR11/report/guide/source/handoff and fetched remote branches. Baselinec963a9f retains runtime1c374cb (prior run114:979/0/0). Review found relevant cancellation work in origin/codex/cargo-cancellation. Selectively reused0f1587e,4d1f64f,06765d0 and its safe fuel recheck; reused CompanyOfferRefresh schema17/18 receipts. No unrelated donor UI/refactor or other branch/PR merge. New economy schema19 preserves old ledger/cargo/financial history, fleet2 and career3; legacy camp companies open at zero rather than copying money. Corrupt/future stores refused/preserved.

Continuation commits: b4b0a3e (enterprise/passenger/construction core),2720463 (integrated journey/cancellation),d16cf60 (observation recovery),7273330 (cargo parent pending lock/docs),2953041 andcf410c0 (screenshot-driven selector fixes).

## Verification and failures preserved

- Exact full command: `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-alpha-complete-11` (PowerShell7; entry point sets local caches).1014/0/0; build0 warnings/errors. Earlier local -05:1012,-06:1013,-07/-08/-09/-10:1014, all passing. Focused observation -02:28/0/0.
- [run116](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46402892257):1012 regression/guards/LoadingWpfSmoke passed; new UI fixture's `Single()` on mixed passenger demand failed, fixed to select company source. Diagnostics15371111767 retained/downloaded.
- [run117](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46403985375):1014 regression/guards/LoadingWpfSmoke passed; old cargo pending-plan parent lock assertion failed after donor per-button guard integration. Restored pending/busy parent lock with separate edit/cancel guards; assertion preserved. Diagnostics15371392625 retained/downloaded.
- run118 superseded/cancelled by screenshot fixes. [run119](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46425945354) PASSED all regression1014/0/0, guards, both WPF, CLI, package/uploads on clean merge3e77598e586df8e0ab91ae624ff075c74692043e (tree identical2953041). Both stderr empty, all11internal hashes checked; ZIP3b2ab3b512912903800f2b299b99cd61d5cc746d426462a65b9813887db1ed7d. Screenshots then exposed still-blank selected labels despite selected-ID assertions; cf410c0 strengthens rendered-name checks and fixes binding. Do not use run119 as final retained candidate if run120 succeeds.
- Other early failures: Safari tip expectations, imported fuel recovery/schema fixture, missing gateway supply, explicit pilot-responsibility airport policy assertions, invalid zero-rate observation test listing. Logs retained. No test skipped or weakened to obtain passing status.

## Verification sequence (completed; final receipts below)

1. Inspect run120 oncf410c0. If failed, fetch retained diagnostics, fix the actual issue, preserve assertions and run full hosted pipeline on the next runtime. No local WPF execution.
2. Download successful final development/diagnostic archives, verify API digest, every internal checksum, clean source/run/SDK receipts, TRX counts and both stderr; inspect actual company/construction/passenger/market screenshots. Never execute downloads.
3. Retain verified final ZIP as versioned asset in an **unpublished draft** GitHub release (helper `.ci-output-alpha-api/retain-candidate.ps1` only after inspecting no conflicting release). GitHub connector has no release-asset tool; existing git credential/API fallback is available. Inspect remote before retrying any mutation. No public publication or merge.
4. Record final CI/artifact/checksum/draft-release receipt in acceptance/handoff/PR11, commit/push evidence/docs only, inspect resulting check status. Player guide and live checklist are already updated. Keep durable runtime artifact tied to its exact tested commit, not a later evidence-only commit.
5. Remaining human acceptance: exact-candidate local launch and live MSFS scenarios under separate artifact/scenario authorization; extended play/balance. Checklist and limitations: `docs/playable-alpha-msfs-checklist.md`, `docs/playable-alpha-acceptance.md`. H125/platform missions, visible passenger models, spawning/failures and unqualified aircraft profiles remain gated.

## Final verified runtime and retained candidate

Run120 PASSED on runtimecf410c013559c97f47b41e0c04ac64d953af6e2c, clean identical-tree mergecde5a17eeccaf41b50b67adebf55b5324c05df43:1014/0/0, Release0 warnings/errors, nine guards, both WPF with empty stderr, CLI, package/uploads. Receipts/TRX inspected. Final selected names visibly render; company/construction/passenger/market screenshots reviewed and selected PNGs committed as evidence. The previous action list above is completed through artifact retention; only final evidence/PR receipt and human acceptance remain.

Build artifact15380479035 ZIP39f81c5d289e20dbe6038001d5b31f3a8eed30180dc6e1eb62415021445c8364; executable4e6175430171a7ca9ccaa257d82a134ce72bcb50eada9834faa9aa35dc5dd9c5; all11internal hashes matched. Diagnostics15380738526 ZIPf92b9dfc1388721bbe0c2dfaed5297c59edbeb24c885ad988931b28660c32081. Downloads never executed.

Created **unpublished** draft release463401469, proposedv0.2.0-alpha.1-candidate, exact runtime targetcf410c0: https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-d311789494b84c4c94a6 . Assets812773889 Windows ZIP and812773705 synthetic diagnostics, plus checksum/guide/checklist/notes; server digests match. Inspect remote before retrying any external action. No merge/public publication. Only final evidence/docs commit follows this runtime; original.local-evidence remains untracked.

Remaining: owner review/merge decision, explicit exact-artifact/scenario approval for local/live testing, manual checklist and extended balance/playtest. No outstanding fundamental implementation is being silently deferred; simulator qualification/visuals/platforms and initial construction/refund/retirement limitations are explicitly listed in the report. Do not claim a live-accepted or long-duration playtested game from these synthetic/hosted results.

## Post-evidence smoke rendering recovery

Evidence-only run121 passed regression1014/0/0 and guards, then the new rendered-name assertion ran before the collapsed company selector template rendered. Selected object/ID assertions passed; the same application sources passed run120 with screenshot-proven names. Diagnostics15383910347 (ZIPd7dd7226ba315d20a3d6f0719d86fae971e68850e0e4d21731bbb20a791e475b) retained/downloaded. Smoke now forces layout, yields120ms through the dispatcher, forces layout again, saves pre-assert diagnostic screenshots and retains the exact visible-name assertion. No application/runtime or simulator authority change. Hosted verification of this test synchronization follows; inspect its outcome before final reporting. Local SiteUiSmoke Release build passed0 warnings/errors, not executed.

## Selector refresh diagnosis corrected

Run122 retained the same visible-name failure after explicit layout; diagnostic alpha-companies-render-check.png proves a real intermittent blank selection, not merely a timer. The initial timing diagnosis was insufficient. Runtime now retains reference-stable observable company/project rows and updates their financial/project state in place, avoiding immutable item/list replacement under selected ComboBoxes. All visible-name assertions remain, with three additional actual deposit/withdraw cycles checking both visibility and capital conservation. Desktop candidate version advances0.2.0-alpha.2. Local full BuildTest -12:1014/0/0, zero warnings/errors (before the extra WPF cycles, whose project is built by hosted CI). The earlier alpha.1 draft is historical; do not publish it as the final candidate. Follow-up runtime/CI and new retained alpha.2 asset are required.
