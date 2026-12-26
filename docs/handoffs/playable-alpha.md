# Playable-alpha completion handoff

## Current playtest — build 10 geographic mission map

Matt requested [last-known centring and airport mission selection](../specs/mission-airports.md) on PR #11. Baseline `e5bb33b` passed [run 138](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51016590900). Reused the existing Mapsui/OpenStreetMap prototype, validated tracking display and Flight desk routes. The map reads the current aircraft or verified walking position and retains no player coordinates of its own. Board actions remain explicit. No changes to saves, qualification, cargo or money.

Local verification with SDK 8.0.424 used the project caches. The first smoke compilations caught CS0176 on the attribution handler and duplicate local names in the smoke fixture. After correcting those, the smoke project compiled cleanly and the first full working tree on `e5bb33b` passed 1,049/0/0. Hosted [run 139](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51908828262) at `bd80a29` passed 1,049/0/0 but failed SiteUiSmoke on first map display. The WPF line received an invalid X1 before Mapsui had a usable viewport. [Failure evidence](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51908828262/artifacts/17896128494). Deferred initial centring until the map has dimensions and guarded drawing against invalid resolution.

The second local run on `bd80a29` with the viewport fix passed 1,048, failed one and skipped zero. The existing `Live_station_diagnostics_do_not_subtract_frontier_manifest_cargo` found more than one matching live station at line 444. No cargo implementation or assertion changed. The focused rerun passed all 14 and the following full run passed 1,049/0/0, zero build warnings or errors. If the intermittent failure recurs, inspect the fixture's synchronization context and delivery order of loading notifications.

```powershell
$env:DOTNET_CLI_HOME="$PWD/.tools/home"
$env:NUGET_PACKAGES="$PWD/.tools/nuget"
.tools/dotnet/dotnet.exe build tests/SiteUiSmoke -c Release --no-restore
./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-map10/local
./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-map10-b/local
.tools/dotnet/dotnet.exe test tests/Tests -c Release --no-build --filter "FullyQualifiedName~Live_station_diagnostics_do_not_subtract_frontier_manifest_cargo|FullyQualifiedName~FlightDeskTests"
./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-map10-c/local
```

[Hosted run 140](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51909214942) verified `c287af79927db4442163db805982580406a952d1` via identical clean merge tree `929316cc0e2ce4f9bb4cd6e8700531eae1a6ed0c`. Same hosted commands as run 137 below. Release compiled with zero errors or warnings. All 1,049 tests passed with zero failures and skips. Both WPF programs, failure guards, CLI review and packaging passed. Inspected both [map screenshots](../playable-alpha-acceptance.md) from the synthetic career, including the rendered OpenStreetMap background and filtered Arandis offers.

Verified the two [run archives](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51909214942), eleven manifest entries, six [unpublished draft assets](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-adf30a409e3bd8c67ac8) and local shortcut target by SHA-256. Installed the unsigned candidate alongside build 9 and verified a private backup of 45 files. No game launch locally, personal save edits, simulator test, installation of scenery, merge or publication. Next check the [map playtest](../playable-alpha-msfs-checklist.md) in a live session with the player, including reopening the map disconnected and checking the last observation. The informational route line is omitted across the date line.

```text
8fb9542143f05bf98adb52203d9e6a3dff3c42c249d9731743bc89f23d94bab4  FrontierPilot-0.2.0-alpha.10-win-x64.zip
067ce74cd2b4e2efdaa9cac27a5c5c1e2d10983ee8db36da3ed77d2475d1e792  diagnostics.zip
e48a47eeb0259f393a2dcd73d0738505df9825dfa7d6ccf1396e080e80989ce7  application/FrontierPilot.exe
```

## Previous playtest — build 9 flight experience

Player confirmed cargo loading on build 8. [Flight experience scope](../specs/flight-experience.md) on PR #11 adds an economy snapshot observer, phase banner, route selection chart, flight log, progress and destination stock. These are projections over existing records. No simulator writes, schema changes or new payment authority. The loader and banner share the same outside authorization expiry rule. A verified landing refreshes delivery cards without reloading a local plan on ordinary samples.

Local SDK 8.0.424, working tree on `846de48`. Ran `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-flight9/local` with 1044 passed, one failed, zero skipped. The banner compared an injected synthetic authorization time with wall time. Shared the loader check and passed the fixture clock explicitly. The first smoke compilation also reported CS0252, fixed by comparing the selected record by value. With project caches, `.tools/dotnet/dotnet.exe build tests/SiteUiSmoke -c Release` and `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-flight9-b/local` then passed with no warnings or errors and 1045/0/0.

[Run 136](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51014603015) on source `36c2ef74eb061dec1313baee0784010c00179c6c`, clean merge `ba1b555f464d86261a77d53df593f28bcd80429c`, passed Windows CI. Screenshot review identified repeated distance labels and identical offers, low contrast and stale empty-state instructions. Grouped only equivalent offers, preserving accepted work, and added coverage for operator identity, arrival phases and Safari tips. Local working tree on `36c2ef7` passed `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-flight9-c/local` with 1047 passed, zero failed or skipped, zero build warnings or errors.

[Windows run 137](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51015566067) verified source `d406fdd950c43c77d49c6456687b9c8a778e4a9f` through the identical clean merge tree `e5fd803e0bd6420519e0892824952f93d2d25adc`. Release built with zero warnings and errors. The TRX records 1,047 passed, zero failed, zero skipped. Both WPF programs, the failure guards, the offshore CLI review and packaging passed. [Workflow](../../.github/workflows/windows-ci.yml) commands on the hosted runner were

```powershell
./scripts/Invoke-Verification.ps1 -Stage BuildTest -DotnetPath dotnet
pwsh -NoProfile -File ./scripts/Test-VerificationGuards.ps1
./scripts/Invoke-Verification.ps1 -Stage Smoke -DotnetPath dotnet
dotnet src/App/bin/Release/net8.0/FrontierAirportBuilder.App.dll review-offshore-roundtrip .ci-output/screenshots/synthetic-offshore-roundtrip.jsonl > .ci-output/offshore-cli-review.json
./scripts/Invoke-Verification.ps1 -Stage Package -DotnetPath dotnet
```

Verified the [Windows ZIP](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51015566067/artifacts/17529006688), [diagnostics](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51015566067/artifacts/17529181184), eleven manifest entries and six [unpublished draft assets](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-f0fe4dc6805649a3762a) by SHA-256. Product version 0.2.0-alpha.9, file version 0.2.0.8. Reviewed the [four hosted WPF captures](../playable-alpha-acceptance.md). Installed alongside build 8, verified a private backup of 45 existing data files, and checked the updated desktop shortcut against the downloaded executable. No local launch, personal save changes, simulator test, scenery install, publication or merge.

```text
55e11bb3355fcccf8f4b7d69ab725fc9800654680f42edec39a3189e23cdc8ec  FrontierPilot-0.2.0-alpha.9-win-x64.zip
b6a6ee2ce824ad82f2736dd48482a04398105874f0a337ebcd3db29b905e265b  diagnostics.zip
d965c5cd33f0d047f46a0cf5fdfd995a00bec240eea1f13c505d1192b68498f8  application/FrontierPilot.exe
```

Next use the [live checklist](../playable-alpha-msfs-checklist.md) with player approval. Prioritise a multi-stop flight, the transition from recorded arrival to verified unload, and a restart to compare the debrief with the ledger. Retain this exact candidate for comparison if the branch moves.

## Previous playtest — build 8 cargo identity recovery

On draft PR #11, [implementation](https://github.com/MoneyWithMatt/frontier-pilot/commit/5baaacceb2c8ab11edf7352f4054342d919ae4a4) adds [explicit company aircraft confirmation](../specs/cargo-aircraft-link.md) in the cargo footer. The prior link explained the rejected new load despite a confirmed career type. No personal records were edited. No save migration or authority change.

Local SDK 8.0.424 on `2aa30a7` with the implementation in the working tree. Ran `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-link8/local`, then `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-link8-final` after refining the ground check. Both passed 1042/0/0. With repository caches, `.tools/dotnet/dotnet.exe build tests/SiteUiSmoke -c Release` passed. No build warnings or errors.

[Hosted run 134](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50759498683) verified clean merge `80a7156dad1ef3663ec7a8c231b3d429973edfbd`, same tree as `5baaacc`. Windows CI ran `./scripts/Invoke-Verification.ps1 -Stage BuildTest -DotnetPath dotnet`, `pwsh -NoProfile -File ./scripts/Test-VerificationGuards.ps1`, `./scripts/Invoke-Verification.ps1 -Stage Smoke -DotnetPath dotnet`, the [CLI replay](../../.github/workflows/windows-ci.yml) and `./scripts/Invoke-Verification.ps1 -Stage Package -DotnetPath dotnet`. All passed, 1042/0/0, empty WPF error logs. [Evidence and limitations](../playable-alpha-acceptance.md). Inspected the actual synthetic screenshot, TRX and package receipts. Verified both archive digests, all 11 manifest entries and six assets in [unpublished draft 490898677](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-e8675ff0aac8ebb1e174). Windows ZIP SHA256 `99bca5da28c4bea65b18fc9dba656700e7c152aae95d4eeb84309bd0c76982d0`. EXE SHA256 `e51f77f22fc2d4d954034be96a008be118cf384337e8bafb9cc813ddc38bf156`.

Staged alongside build 7 after checking a fresh local backup. Verified the shortcut target without executing it. Private untracked evidence remains outside commits. No merge or publication. Next use the [manual checklist](../playable-alpha-msfs-checklist.md) to check the dialog and real station readback with player approval. No live MSFS acceptance claimed.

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

[Run 131](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50097292634) passed 1039/0/0 with all hosted checks on fadf5e7. Verified archive digests, eleven file hashes, clean receipts and TRX. A copied-state probe separately confirmed the desk reads the existing account and selected aircraft without changing the economy revision. No local app launch. Screenshot inspection found a visually blank collapsed picker despite a correct open dropdown, 38-pixel grid rows clipping routes, repeated suggestions, and low button contrast. Held this build back. The follow-up opts out of the implicit empty TextBlock collapse for those inline labels, sizes rows to content, pins reservation actions and samples distinct routes without hiding accepted work. Adds visible closed-picker and route checks. Local fadf5e7 plus follow-up, `.tools/dotnet/dotnet.exe build tests/SiteUiSmoke -c Release` and `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-desk7-full`: 1040/0/0, zero warnings/errors. Await hosted verification for the follow-up.

### Flight desk deployment

[Run 132](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50098890445) on clean merge `92f38ebe42f16595f1f90cc754ff9226237a10d2` matches source `b74557e76f3515a8f5e16d85366287234731a414`. Passed 1040/0/0, zero build warnings/errors, guard checks, both WPF programs, CLI and package. Inspected TRX and receipts, empty WPF stderr, assignment navigation and picker checks plus [screenshots and hashes](../playable-alpha-acceptance.md). Private read-only briefing check on copied data passed with unchanged economy revision and selected aircraft. Verified bundle and installed alongside the prior candidate, with a matching save backup and the existing shortcut retargeted. Original untracked local evidence preserved. [Draft 486664388](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-30715a582a47067d86b1) remains unpublished. No merge, new local application execution by the agent or live MSFS operation. Next have the player try the [two-flight playtest](../flight-desk-playtest.md) and inspect the cargo selector on their own system. Separate follow-up needed for base-coordinate reconciliation and a debrief after landing.
