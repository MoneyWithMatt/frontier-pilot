# Playable-alpha completion handoff

## Current startup repair / local playtest state — 2026-12-11

Latest application commit73b147f0bc383782c80caec5c07487d2a7fbc6f6, tested clean identical-tree merged05cd5df9ff7b9b849eaa3c5c825350457ab849b. Alpha.3/FileVersion0.2.0.2 fixes schema2 airport-cache Conflicts startup compatibility, reusing prior branch6c03807 wire shape and retaining warnings/coordinates/strict validation. Screenshot report was a real missed save-format integration, not corrupt user progress. No personal JSON/career reset used.

[Run126](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/48762149378) PASSED1025/0/0, zero warnings/errors, nine guards, both WPF, CLI, package/uploads. Local focused23/0/0, full1025/0/0 with exact commands in current acceptance report. New actual synthetic MainWindow schema2 startup enters gameplay and preserves cache bytes. All11internal artifact hashes and API ZIP digests verified; both WPF stderr empty, screenshot reviewed. No live simulator acceptance.

Build16510903245 ZIP2a2d8a280dd28f336d7707cefee5f9de1184787f9c897b8d5461a5fcf7ac2a73; executable02ab006508edf85bc138f70042532c8c1b499f51d3d8a0142f49b32f805e0e9d. Diagnostics16511113094 ZIP23f618ca89bc61330e4d22ebf7e39680e18be53134d33b61f61228b9bbedbf98. Final durable alpha.3 receipt added below.

Exact tested build staged alongside the still-running old error window at a versioned local dist directory; existing Desktop shortcut now targets alpha.3. Backed up and hash-checked34current state files. Private deployment receipt/backup paths are in ignored .ci-output-cache-playtest-* and the candidate directory. Previous executable/process, personal cache and Community left intact. Agent did not launch/restart/close the app or perform simulator/payload/scenery actions. Next: user closes old error window and opens updated Desktop shortcut; agent launch/live scenarios still require exact-artifact/scenario authority. First inspect existing career/fleet/cargo, never Delete Career to bypass this error.

Later commit changes evidence/docs only; runtime remains73b147f. No merge/publication. Original.local-evidence preserved. The alpha.2 status/history below is superseded for current playtesting.
## Current objective and outcome

Matt's full2026-11-30 implementation request remains authoritative: complete existing `codex/playable-alpha` / draft [PR11](https://github.com/MoneyWithMatt/frontier-pilot/pull/11). [Specification](../specs/playable-alpha.md), [current acceptance/limitations](../playable-alpha-acceptance.md), [guide](../playable-alpha-player-guide.md), [live checklist](../playable-alpha-msfs-checklist.md).

The integrated initial loop is implemented and synthetically accepted: career wages/tips → rental/independent cargo/passengers → purchase → funded/material-backed airfield → company/resource operations → funded airline services → personally flown jobs → restart. Live MSFS and extended human play/balance acceptance remain pending. Do not equate automated tests with native aircraft/station/platform/scenery qualification.

Last application/validation commit: **7d2aa695ef1309b7abc1f34883ae5d4dae8eb6ae**, alpha0.2.0-alpha.2 (FileVersion0.2.0.1). [Hosted run123](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46429260472) PASSED on clean identical-tree merge54e65a4f413db7357c8e5564aa4078b9d08d0d64:1014 passed /0 failed /0 skipped, zero Release warnings/errors, SDK8.0.424, nine guards, both WPF smoke, CLI historical review, packaging/uploads. Receipts/TRX/empty stderr and actual screenshots independently inspected. Later evidence-only commits do not change this retained application runtime.

Only original `.local-evidence/` is untracked and must remain untouched/unstaged. Ignored downloads/helpers are under `.ci-output-alpha-api/`. No private saves/config/SDK installers/distributions are committed. No new local executable/WPF/MSFS/Package Tool execution, scenery installation or personal-save mutation. No merge/public release or repository-setting change. Only GitHub-hosted Windows CI; no subagents.

## Implementation and persistence

- Named Airline/ResourceOperator companies, separate ledger accounts/capital, company purchases/fleet access, existing/global airport bases, resource-operation assignment.
- Airline allocation over real existing cargo/passenger demand. Customer gross and pilot expense settle atomically; company-funded journeys hold their own cash; route creation generates no customers or stock.
- Independent physical passenger and observation contracts alongside existing multi-stop cargo; no salary overlap. Safe unboarded cancellation, existing loaded-cargo recovery, debt preserves existing work, observation commitments and salary/contract monitor separation.
- Immutable construction quote/funding, partial airborne/timed-ground deliveries and inventory consumption, matching-completed-plan compilation gate, later phases and grandfathered old saved airports. No new scenery implementation/authority.
- Safari configurable10% tips; existing wages and configurable market/construction/founding policies. Core production/consumption/UTC rules retained.
- Economy schema19 retains prior market/cargo cancellation/refresh receipts and adds default-empty enterprise/development state. Existing camps migrate to zero-opening company accounts without copying personal money or rewriting old contracts. Fleet2/career3 retained. Corrupt/future stores preserved/refused.
- Final selector fix keeps reference-stable observable company/project display rows, updating state in place. WPF tests retain names across three actual deposit/withdraw cycles and verify capital conservation.

## Baseline and branch review

Inspected PR11/report/guide/handoff/source/history and remote branches. Baselinec963a9f retained runtime1c374cb/run114979/0/0. Selectively reused relevant cargo-cancellation branch work0f1587e,4d1f64f,06765d0, safe fuel recheck and schema17/18 refresh receipts. Other branches/PRs remain unmerged; no unrelated donor UI/refactor. Continuation commits and detailed decisions remain in history/report.

## Exact verification and retained evidence

Latest full local command: `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-alpha-complete-12`:1014/0/0, zero warnings/errors, sourcef7596a1 plus application changes committed7d2aa69. WPF project Release build also passed0 warnings/errors; never executed locally. Hosted run123 includes the additional repeated WPF control cycles.

Hosted commands: `./scripts/Invoke-Verification.ps1 -Stage BuildTest -DotnetPath dotnet`; `pwsh -NoProfile -File ./scripts/Test-VerificationGuards.ps1`; entry point `-Stage Smoke`, then `-Stage Package`; exact CLI check in `.github/workflows/windows-ci.yml`.

[Development15384567012](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46429260472/artifacts/15384567012): ZIP29a1307d8991778bb4e097002d2e7444b8b440a7d333ccca289980d9eae17b33; executableaf3d80ce2dbce35af8d2fbd2b744aad229d763ca25d7c36f6b57a160a202685f; all11internal hashes matched. [Diagnostics15384446832](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46429260472/artifacts/15384446832): ZIP5bfc7aa65d4b306c1c0af692d5c7f10fbc09d2295d5bb33a16389c2400aa8f39. Downloads not executed. Actual company/construction/passenger/market screenshots reviewed and selected PNGs stored in evidence/playable-alpha. Synthetic market deposit$100 differs from production$600.

Durable final alpha.2 draft-retention receipt is added below. Earlier alpha.1 draft463401469 is superseded historical evidence, not the final playtest candidate. No public release publication. Inspect exact remote state before any retry/mutation; GitHub connector lacks release-asset tools, so ignored helper uses GitHub API and in-memory existing git credentials, never logs secrets.

## Preserved failures

- Run116:1012 regression/guards/LoadingWpfSmoke passed; new Single() fixture incorrectly assumed a one-source passenger board. Fixed source-specific selector; diagnostics15371111767.
- Run117:1014 regression/guards/LoadingWpfSmoke passed; cancellation donor removed parent pending-plan lock. Restored busy/pending parent lock while preserving in-flight cancellation and separate stronger editing guards; assertion retained. Diagnostics15371392625.
- Run118 superseded/cancelled. Run119 complete pass, then screenshots exposed blank selectors. Run120 complete pass onalpha.1, but runs121/122 reproduced intermittent visible-name failure. Timing-only diagnosis was insufficient; run122 pre-assert screenshot proves it. Fixed actual immutable list/item replacement with stable observable rows; strengthened repeated-capital UI checks pass run123. Diagnostics15383910347/15384885861 retained.
- Earlier local failures: Safari tip expectations, imported fuel recovery/schema fixture, missing gateway supply, explicit pilot-responsibility airport policy changes, invalid zero-rate observation fixture. Logs retained in ignored outputs. No skip/weakening to get green CI.

## Remaining work / exact next action

Owner review/merge decision and exact-artifact/scenario authorization for local/live playtesting; follow manual checklist, retain failures and tune balance after extended play. No further fundamental implementation is silently deferred. H125/platform transport, visible passenger models, spawning/failure/maintenance authority, additional native station qualification and current scenery acceptance remain explicitly gated. Initial construction expansion uses a replacement quote; material/ground-order refunds and service retirement are limited, as documented.

Before resuming: inspect status/current HEAD, PR11/checks, this runtime/draft receipt and later commits. Do not repeat acquisition/upload/publication/install actions blindly. Do not replace the retained candidate with a later documentation-only artifact without explicit evidence review. The handoff is not permission for local executables, simulator operations, merge or publication.

## Final alpha.2 draft receipt

Unpublished draft463419886: https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-8366185d18b47ca6b8bd ; proposedv0.2.0-alpha.2-candidate; exact target7d2aa695ef1309b7abc1f34883ae5d4dae8eb6ae. Windows asset812827619 and diagnostics812827422 digests match the verified run123 archives; guide/checklist/checksum/notes retained. Previous draft463401469 explicitly marked Superseded, remains unpublished and its assets preserved. Inspect these IDs directly before any retry; do not replay uploads. No merge/public publication.

## Local playtest preparation — 2026-12-11

Matt requested local playtest setup. Reverified retained run123 ZIP and all11bundled hashes; exact alpha.2 executableaf3d80ce2dbce35af8d2fbd2b744aad229d763ca25d7c36f6b57a160a202685f. Prior stable installation matched its own deployment receipt. With Frontier Pilot closed, backed up all34existing desktop-state files and independently matched their hashes; atomically preserved the old distribution and installed the verified hosted candidate at the existing stable distribution path. Existing Desktop shortcut refreshed. Local deployment receipt and PLAYTEST-START-HERE.txt record private backup paths, source/build/hash and rollback pairing; save backup/private receipt remain in ignored local outputs, never source control.

MSFS was already running; no simulator action, payload write, scenery operation or new executable launch occurred. No tests rerun/rebuild needed: copied exact tested artifact, validated bytes only. Current source application remains7d2aa69; this note is documentation only. Exact-artifact launch and initial UI/read-only tracking scenario approval remains pending under AGENTS.md. First launch may migrate schema18→19; retain matching old executable AND pre-launch save for rollback. Start by reviewing existing career/fleet/active cargo; do not reset personal progress for the test.

## Startup cache compatibility repair — 2026-12-11

Matt opened alpha.2 and reported the setup-screen error: unmapped Conflicts member in SimulatorAirportCache. Read-only inspection identified schema2/known conflict records from prior branch6c03807; current alpha reader only accepted schema1. No user cache/career was edited or deleted. Restored the existing conflict wire shape, strict schema1/2 validation, retained warning semantics, roundtrip persistence and original route preservation. Added legacy/schema2/malformed/future/unknown-field tests and an actual MainWindow synthetic schema2 startup assertion/screenshot. Candidate advances0.2.0-alpha.3/FileVersion0.2.0.2.

Local: focused cache23/0/0 (`.ci-output-cache-compat-focused02`); full `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-cache-compat-full`:1025/0/0, zero warnings/errors, SDK8.0.424; dirty source01c7345 plus repair. SiteUiSmoke Release build passed, not run locally. Initial focused compile failed on target-typed single params-array fixture; corrected to explicit SimulatorAirport, no assertion weakened. Hosted smoke/package pending on the repair commit. Exact next step: inspect hosted result, verify packaged hashes/receipts/startup screenshot, stage the fixed tested build without closing a user window, and record/update PR11. Do not clear the user's Conflicts to bypass validation or claim local/live acceptance from synthetic results.

Alpha.3 durable draft478006191: https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-ce7cf3f79a6b4a862acb ; target73b147f0bc383782c80caec5c07487d2a7fbc6f6. Windows asset864851968/diagnostics864851779 server digests match verified run126 ZIPs. Guides/checksum/notes retained. Alpha.2 draft463419886 marked Superseded; no assets deleted, no public publication/merge. Do not repeat uploads/deployment blindly; inspect direct release/deployment receipts first. Current local Desktop shortcut targets versioned alpha.3 directory; old error window/build remains intact until user closes it.

## Extended catalogue startup repair (alpha.4)

Alpha.3 still failed with "Invalid airport cache preserved." The earlier schema 2 writer used an expanded catalogue. [Scope and preservation rules](../specs/airport-cache-compatibility.md). The isolated local reproduction failed in SimulatorAirportStore.Validate before the fix. After the change the same saved data passed destination, fleet and economy startup. A separate probe expecting cargo offers failed because technical coordinate warnings can legitimately disable the employer base. Confirmed that lock remains and the independent offshore observation board has work. No warning removed and no personal files written. Revisit sub-metre scan differences separately with explicit reconciliation rules.

Local source e53ad7b plus runtime/test edits, SDK 8.0.424. With DOTNET_CLI_HOME=.tools/home and NUGET_PACKAGES=.tools/nuget, ran `.tools/dotnet/dotnet.exe test tests/Tests/FrontierAirportBuilder.Tests.csproj -c Release --filter FullyQualifiedName~SimulatorAirportLookupTests --logger 'trx;LogFileName=cache.trx' --results-directory .ci-output-cache4/focused` (29 passed, 0 failed, 0 skipped) and `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-cache4-full` (1031 passed, 0 failed, 0 skipped, zero build warnings/errors). Private copy probe, logs and backup stay ignored. Next check hosted Windows WPF and package receipts, then stage the verified alpha.4 candidate alongside existing versions. Preserve the current window. Local launch and live scenarios require separate approval.

### Alpha.4 validation and deployment

[Run 128](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50045313508) on clean merge `8993c66e293ed9fd5165ab71fcce5b630f887c78` (tree identical to `a10eee3085d4e298d2078982c76057853e3842f7`) passed 1031/0/0, zero warnings/errors, guards, both WPF checks, offshore CLI, package and uploads. [Acceptance report with build digests and screenshot](../playable-alpha-acceptance.md). Confirmed receipts and TRX, both empty smoke stderr logs, extended-catalogue gameplay and unchanged-cache PASS messages, both archive digests and all eleven bundle hashes. The separate isolated service probe loaded a fresh copy, refreshed all relevant boards and accepted an observation assignment that survived reload. It preserved cache bytes, original routes and all warnings. Synthetic runner evidence and private copied-state checks are separate from live MSFS.

Installed the tested alpha.4 alongside prior versions and retargeted the Desktop shortcut. Verified the target and hash and matched all backed-up original files before deployment. Existing process and personal saves left alone. No launch by the agent, no scenery or payload operation. Unpublished [draft 486288970](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-fc5f265bdab631c85860) targets a10eee3. Windows asset 895592735, diagnostics 895592540 and all four companion assets matched their local digests. Preserve prior candidates. No merge or release publication. Next step is owner verification of startup and an approved live flight. A coordinate warning can still block cargo from a base. Do not bypass it or reset the career.

## Cargo crash and career flight desk

Alpha.4 Windows exception reports traced tab-open crashes to WPF Run.Text writing back into read-only FleetAircraftRow labels. Reused the fix and static guard from 832eed9 in 7487920. [Run 130](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50058441497) passed 1032/0/0 and opened the company manifest, but failed a new immediate dropdown registration check. The next test waits for the popup to render and requires the selected row to be visible with the exact type and registration. No assertions skipped. The gameplay landing page uses the existing boards, assignment IDs and ledger. [Spec](../specs/flight-desk.md).

Local SDK 8.0.424, 7487920 plus desk edits. With the repository caches, ran `.tools/dotnet/dotnet.exe test tests/Tests/FrontierAirportBuilder.Tests.csproj -c Release --filter 'FullyQualifiedName~FlightDeskTests|FullyQualifiedName~DesktopBindingTests' --results-directory .ci-output-desk6-focused --logger 'trx;LogFileName=desk.trx'` (9/0/0). `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-desk6-full` passed 1035, failed 4, skipped 0. The fake builder used the default local economy and encountered real construction enrollment. Passed a temporary career store to those tests, preserving the full construction check and every assertion. Repeated with `-OutputDirectory .ci-output-desk6-full02` and passed 1039/0/0, zero warnings/errors. Release SiteUiSmoke built locally but not launched here. Next verify the hosted desk, exact assignment, manifest, dropdown and package before installing. No new simulator validation.
