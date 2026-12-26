# Playable alpha 0.2 — integrated acceptance report

## Build 10 — geographic mission map

The map opens on the latest tracking position. Without history it shows a labelled base or departure. Click a numbered airport to preview its missions. Select a flight to highlight the route, then review it on its original board. [Player guide](playable-alpha-player-guide.md)

[Windows run 140](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51909214942) tested source `c287af79927db4442163db805982580406a952d1` at clean merge `929316cc0e2ce4f9bb4cd6e8700531eae1a6ed0c` with an identical tree. Zero Release warnings or errors. All 1,049 tests passed, zero failed or skipped. Verification guards, both WPF smoke programs, offshore CLI review and packaging passed. [Windows ZIP](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51909214942/artifacts/17897110987) · [Diagnostics](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51909214942/artifacts/17897180756) · [Unpublished owner draft](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-adf30a409e3bd8c67ac8) · [Earlier failures, commands and hashes](handoffs/playable-alpha.md)

The [overview](../evidence/playable-alpha/build10-mission-overview.png) and [Arandis airport selection](../evidence/playable-alpha/build10-mission-map.png) are actual WPF captures with synthetic tracking and jobs. The test measured the viewport centre, panned, updated tracking, recentred, clicked both ends and checked the original job ID without reserving it. Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). Uncached detail requires internet. This is a planning aid and does not qualify airports. Live MSFS verification remains pending.

## Build 9 — follow a flight and see what changed

The player confirmed cargo loading on build 8. Build 9 keeps that handling workflow and adds a clickable phase banner, an interactive route chart and a flight log with debriefs, milestones and delivery outcomes. All three use existing career records. No save migration is required.

[Windows run 137](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51015566067) tested source `d406fdd950c43c77d49c6456687b9c8a778e4a9f` at clean merge `e5fd803e0bd6420519e0892824952f93d2d25adc` with an identical tree. Release built with zero warnings or errors. All 1,047 tests passed, zero failed or skipped. Both WPF smoke programs, verification guards, offshore CLI review and packaging passed. [Windows ZIP](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51015566067/artifacts/17529006688) · [Diagnostics](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/51015566067/artifacts/17529181184) · [Unpublished owner draft](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-f0fe4dc6805649a3762a) · [Commands and hashes](handoffs/playable-alpha.md)

| Playtest step | Automated evidence |
| --- | --- |
| Choose a flight | [Flight desk](../evidence/playable-alpha/build9-flight-desk.png) and [Mission map](../evidence/playable-alpha/build9-mission-map.png) use current offers. Selecting a marker opens a preview. Equivalent offers are grouped and accepted flights remain separate. |
| Handle cargo | The [status banner](../evidence/playable-alpha/build9-company-cargo-manifest.png) follows the reservation across screens. Tests distinguish proposals, approved plans, verified loads, tracking interruption and readiness for departure. A verified landing refreshes the delivery cards. |
| Review the outcome | The [debrief](../evidence/playable-alpha/build9-flight-debrief.png) shows both stops in the delivery history. Tests cover selecting an earlier leg, partial deliveries, deferred wages, airline proceeds, passenger and patrol settlement, Safari tips and reopening saved progress. |

These are actual WPF captures with synthetic flights. Live MSFS validation of build 9 is pending. The offline chart compares routes. Stock shows current levels and can change after delivery. Rent per leg is an estimate based on verified time, while the existing bill uses cumulative aircraft time. Follow the [player guide](playable-alpha-player-guide.md) and [live checklist](playable-alpha-msfs-checklist.md).

## Build 8 — aircraft link in Cargo

A career can recognise the loaded variant as an eligible Bonanza while the selected fleet aircraft still has only an earlier simulator title linked. Cargo now explains the mismatch and offers **Review aircraft link…** for an eligible company aircraft. Declining leaves the link unchanged. Confirmation records the exact identity with an unverified package version and keeps the station proposals. Saved manifests remain tied to their original aircraft.

[Windows run 134](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50759498683) tested source `5baaacceb2c8ab11edf7352f4054342d919ae4a4` at identical clean merge `80a7156dad1ef3663ec7a8c231b3d429973edfbd`. Release had zero warnings or errors. All 1,042 tests passed, zero failed or skipped. Guards, both WPF programs, offshore CLI review and packaging passed. [Windows ZIP](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50759498683/artifacts/17419917016) · [Diagnostics](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50759498683/artifacts/17419917025) · [Synthetic WPF screenshot](../evidence/playable-alpha/cargo-aircraft-link.png)

- The automated Safari fixture switches synthetic B36TP and A36 titles. Both 10 and 20 kg proposals survive confirmation. Ground tracking and a separate plan precede one synthetic application from 14.536 to 44.536 kg. Stale observations, movement away from base, airborne state and changed selection, type or object cannot reuse a review.
- The separate WPF fixture uses 10 and 25 kg. It verifies the visible prompt, disabled loading action and preserved assignments, calling the confirmation handler directly. The native Yes/No dialog, actual Black Square station limits, live avatar handling, MSFS retention and a flown delivery await the [manual check](playable-alpha-msfs-checklist.md). A proposed weight is no assurance of station capacity.

## Flight desk and cargo manifest

The active career opens on **Flight desk**. It shows the pilot, employer, selected aircraft, available funds, personal receipts and a suggested goal. Current commitments come first. A shortcut opens the existing board or handling screen. A player must still accept the offer, load the aircraft and complete a verified flight. The cargo page now displays aircraft type and registration through one-way bindings. The base stop message changes once the required time has elapsed. Flight qualification and pay rules are unchanged.

[Windows run 132](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50098890445) tested source `b74557e76f3515a8f5e16d85366287234731a414` via clean merge `92f38ebe42f16595f1f90cc754ff9226237a10d2` with identical trees. All 1,040 tests passed with zero failures or skips. The checks covered all four starting employers, progression goals, partial construction stock and personal receipts. The synthetic WPF journey opened the exact job, reserved a 160 kg shipment, returned to the desk and opened the manifest with the assigned Caravan. It expanded the aircraft picker and verified the visible model and registration, then confirmed the closed picker still displays the same aircraft. Both WPF programs, verification guards, CLI and packaging passed. This is automated evidence. Live cargo loading, payload readback and flight completion on this build are unverified.

[Earlier run 130](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50058441497) failed the immediate popup label check. The revised check waits for the rendered popup and asserts both labels on the selected row. [Run 131](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50097292634) passed, but a screenshot review caught a visually empty closed selector and clipped offer rows. Added visible-route and closed-label checks. Local tests initially had four failures because the fake builder read the default career. Builder tests now use temporary career roots and retain their construction gates. [Commands and handoff](handoffs/playable-alpha.md).

[Flight desk](../evidence/playable-alpha/flight-desk.png) · [Cargo selection](../evidence/playable-alpha/desk-cargo-jobs.png) · [Manifest](../evidence/playable-alpha/desk-manifest.png) · [Two-flight playtest](flight-desk-playtest.md)

[Windows x64 ZIP](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50098890445/artifacts/17137921907) · [Windows verification evidence](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50098890445/artifacts/17137708421) · [Retained unpublished draft](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-30715a582a47067d86b1) for the owner. The ZIPs matched the GitHub SHA256 values and all eleven manifest entries verified. All six retained assets matched their local digests.

```text
88649575a86e2138eb7b708150b5758039d7de880fcbc873f4bb9c43df868790  FrontierPilot-0.2.0-alpha.7-win-x64.zip
d0d85e14b09ddac57cb47b1b34ca17c33d71d1843d20482c49ff79b1467dc549  diagnostics.zip
7519ccd8875bfc8d46f1ee014e2ec2c7bd31183edd6fdbb5f4b08351c94628fc  application/FrontierPilot.exe
```

The prior installation remains intact. The tested candidate was staged alongside it after a hash-checked backup. No private save content was committed. Local app launch and live simulator testing by the agent were not performed.

## Alpha.4 startup repair for the earlier extended catalogue

Alpha.4 fixes the startup error “Invalid airport cache preserved.” Alpha.3 read the conflict records but rejected identifiers saved by the older, extended airport catalogue. The reader now recognises all eleven additional identifiers as historical records in schema 2. Existing warnings and original routes survive. Current offers still use the active catalogue. A technical warning on a base can still leave its cargo board empty.

[Windows run 128](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50045313508) tested source `a10eee3085d4e298d2078982c76057853e3842f7` via clean merge `8993c66e293ed9fd5165ab71fcce5b630f887c78` with identical trees. All 1,031 tests passed with zero failures or skips. Release compiled with zero warnings or errors. Verification guards, both WPF smoke programs, the offshore CLI and packaging passed. The synthetic career startup check included an extended catalogue identifier, entered gameplay and verified unchanged cache bytes. Live MSFS acceptance remains pending.

[Windows x64 ZIP](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50045313508/artifacts/17111022336) and [diagnostics](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/50045313508/artifacts/17110753012) matched GitHub’s digests. All 11 bundle files matched the manifest. The installed executable has ProductVersion 0.2.0-alpha.4 and FileVersion 0.2.0.3.

```text
undefined
```

[Unpublished draft for the repository owner](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-fc5f265bdab631c85860) retains both ZIPs, checksums, player guide, MSFS checklist and notes. [Startup screenshot from the synthetic Windows runner](../evidence/playable-alpha/airport-cache-extended-startup.png).

The old build failed during destination validation in an isolated local reproduction. The repaired workflow loaded the same copied career, fleet and economy. The first diagnostic incorrectly assumed every career must have cargo offers. A retained base warning can prevent those offers. Further isolated checks verified market, freelance, passengers, enterprises and offshore observation, including acceptance with an assigned aircraft and persistence across a service restart. No live flight was run. The local shortcut now targets the verified Windows candidate. The original files and prior builds were preserved.

## Historical alpha.3 startup compatibility repair — 2026-12-11

Alpha.2 exposed a missed existing-save format: simulator-airports.json schema2 from prior airport-review work includes Conflicts; the alpha reader still understood only schema1 and blocked career startup. The repair reuses that known wire shape, accepts schema1/2 without rewriting on load, retains technical conflict warnings/original routes across scans, and still refuses malformed/future documents and unknown fields. No personal cache, career or progress is deleted/edited to work around the failure. [Repair spec](specs/airport-cache-compatibility.md).

Runtime **73b147f0bc383782c80caec5c07487d2a7fbc6f6**, clean identical-tree merge **d05cd5df9ff7b9b849eaa3c5c825350457ab849b**, ProductVersion0.2.0-alpha.3/FileVersion0.2.0.2. [Windows run126](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/48762149378) PASSED **1025/0/0**, zero Release warnings/errors, SDK8.0.424, nine guards, both WPF programs, CLI and package/uploads. Actual synthetic MainWindow startup opens gameplay from a schema2 cache and preserves its bytes; [reviewed screenshot](../evidence/playable-alpha/airport-cache-schema2-startup.png). Receipts/TRX and both empty WPF stderr independently inspected. No new live acceptance.

[Windows artifact16510903245](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/48762149378/artifacts/16510903245), ZIP SHA256`2a2d8a280dd28f336d7707cefee5f9de1184787f9c897b8d5461a5fcf7ac2a73`; executable SHA256`02ab006508edf85bc138f70042532c8c1b499f51d3d8a0142f49b32f805e0e9d`. API digest and all11internal hashes independently matched without execution. [Diagnostics16511113094](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/48762149378/artifacts/16511113094), SHA256`23f618ca89bc61330e4d22ebf7e39680e18be53134d33b61f61228b9bbedbf98`, also matched; Actions expiry2026-12-18. Durable alpha.3 draft receipt follows below; earlier alpha.2 is superseded.

Local exact command `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-cache-compat-full`:1025/0/0, zero warnings/errors, source01c7345 plus repair committed73b147f. Focused cache command `.tools/dotnet/dotnet.exe test tests/Tests/FrontierAirportBuilder.Tests.csproj -c Release --filter FullyQualifiedName~SimulatorAirportLookupTests --logger 'trx;LogFileName=cache.trx' --results-directory .ci-output-cache-compat-focused02`:23/0/0 (caches set per contract). Initial focused compile failure from target-typed single params fixture was corrected; preserved output, no assertion weakened. SiteUiSmoke built locally but only executed on hosted Windows.

Installed the exact tested alpha.3 beside the still-open old error window, preserved that process/build, backed up and hash-checked34current state files, and retargeted the existing Desktop shortcut. No new executable launched by agent, no personal cache edits or simulator/scenery actions. User must close the old error window before opening the updated shortcut. Local private deployment receipt/backups remain ignored. Normal economy migration still requires the usual backed-up-save boundary.

## Original integrated outcome (alpha.2 history)

The continuation on `codex/playable-alpha`, [draft PR11](https://github.com/MoneyWithMatt/frontier-pilot/pull/11), connects personal/company money, company aircraft, airlines over funded demand, independent physical passenger handling, observation contracts and staged airport construction to the existing cargo/economy/scenery systems. The full progression has automated synthetic acceptance. Live simulator acceptance of this combined candidate remains pending; this report does not certify native aircraft configurations or passenger visuals.

Current alpha.2 runtime: `7d2aa695ef1309b7abc1f34883ae5d4dae8eb6ae` (2026-11-30), tested clean merge `54e65a4f413db7357c8e5564aa4078b9d08d0d64` (identical source tree). Local and hosted complete Release checks: 1,014 passed, 0 failed, 0 skipped; zero build warnings/errors. Final receipts follow. No newly modified executable, WPF program, Package Tool or simulator was run locally.

## Previous alpha.2 verification and download (superseded by alpha.3)

[Windows CI run123](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46429260472) PASSED on the exact current runtime above: SDK8.0.424, Release0 warnings/errors, **1014 passed /0 failed /0 skipped**, nine verification guards, **both WPF smoke programs**, historical CLI, self-contained Windows x64 package and all uploads. Clean receipts, TRX counts and empty WPF stderr independently inspected. Three actual deposit/withdraw cycles retain a visible company name and conserve cash; the completed construction project label also remains visible. Final company/construction/passenger/market screenshots linked below were reviewed from this run.

[Download Windows artifact15384567012](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46429260472/artifacts/15384567012), ZIP SHA256 `29a1307d8991778bb4e097002d2e7444b8b440a7d333ccca289980d9eae17b33`; executable SHA256 `af3d80ce2dbce35af8d2fbd2b744aad229d763ca25d7c36f6b57a160a202685f`. API archive digest, all11internal hashes, source/run/SDK/clean-state receipts and static executable ProductVersion0.2.0-alpha.2/FileVersion0.2.0.1 independently matched without execution. [Full synthetic diagnostics15384446832](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46429260472/artifacts/15384446832), ZIP SHA256 `5bfc7aa65d4b306c1c0af692d5c7f10fbc09d2295d5bb33a16389c2400aa8f39`, also matched. Actions expiry2026-12-07; durable final retention is recorded below.

Latest local full command: `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-alpha-complete-12`:1014/0/0, zero warnings/errors, sourcef7596a1 plus exact application changes committed7d2aa69. Additional repeated WPF cycles compiled locally, not executed; hosted run123 includes them. The unchanged verification commands/guards are listed in the earlier verification section. Later documentation-only commits do not change this retained runtime.

The earlier alpha.1/run120 build is historical. Runs121/122 caught an intermittent selected-label regression; the first timing-only diagnosis was insufficient. The production fix retains reference-stable observable company/project rows through treasury/project refresh, while physical/economic authority remains unchanged. Visible-name assertions were retained and strengthened, not skipped. Failed diagnostics15383910347 and15384885861 remain available; no successful claim is based on those failed runs.

## Implemented behavior

- Existing four careers/employer fleets and wages remain; new Safari wages additionally carry a configurable 10% tip, once per salary receipt. Old salary history has no retroactive tips.
- Persistent market/personal purchase/hourly rental behavior remains. Player-company purchases debit the selected company account; company ownership and personal operational access remain distinct. Cargo, passengers and observation retain aircraft commitments through completion/recovery.
- Independent Cargo, Passengers and Observation tabs use the existing mission lifecycle, physical payload/identity guards, flight tracker and completion boundaries. Employment and fixed contract compensation are mutually exclusive. Independent passenger requests are available across careers, subject to genuine type/station configuration support. Native platform operations remain disabled.
- Named Airline and ResourceOperator companies have separate ledger treasuries, recorded deposits/withdrawals, company fleet purchase/projection and existing prospecting-operation assignment. Existing airports and declared worldwide locations can be bases without player airport ownership.
- Airlines publish existing available cargo/passenger requirements, not newly invented route customers. Customer gross is allocated to carrier revenue, with the agreed pilot expense released atomically. Finite company-funded personnel/guest requests reserve their own budget. Internal self-service moves cash between accounts; it does not add external profit.
- Prospecting retains rations consumption, minerals production, UTC ticks and the existing funded import/export contracts. Company-linked operations use that company's money for new orders. Existing old contracts retain their original payer and receipts.
- Saved surveyed airport plans receive immutable, scale/surface-sensitive construction quotes. Funding, partial material stock, airborne delivery jobs, timed ground transport, resource consumption and later expansion phases persist. Ground delivery breaks the unfinished-runway dependency. Only matching completed plans can compile new runways; prior saved airports are grandfathered. Economic completion is distinct from compiled/installed scenery.
- Cancellation/recovery from the existing cargo-cancellation branch was selectively reused, including confirmed cancellation, committed-load recovery and its fresh fuel recheck. Existing payload/evidence/authority guards remain. Other branches and PRs remain unmerged.

## Automated gameplay acceptance

`CompleteAlphaJourneyTests.CareerToPhysicalFreelanceConstructionResourceCompanyAirlineAndRestart` runs production services with isolated synthetic simulator adapters and temporary stores:

| Journey | Observed assertion |
|---|---|
| New save/career/wages | CareerStore profile, no private plane, tracker-qualified two-hour Missionary flight pays $800 |
| Rental and independent cargo | Production market rental/access; real CargoJourney prepare/apply/retained readback, route proof and unload; one reward |
| Independent passengers | Production reserve/manifest/physical board/readback/tracker/disembark; contract receipt, no wage, duplicate disembark inert |
| Rental settlement and purchase | Synthetic 120-second fleet counter accrues $6 at Caravan rate; return preserves history; used C152 purchased by 20 employment hours |
| Survey and construction | Dry-run BuilderViewModel capture, runway/lodge placement and saved plan; fund quote; compilation refused before construction |
| Materials | Personally flown air order with partial physical unload, ground remainder after synthetic UTC advance, stock consumed once; construction gate then passes |
| Resource company | GuardedAvatarSitePresence with explicit synthetic synchronized avatar, camp founding, named company/operation assignment, production, funded rations import personally flown; correct stock and $102.50 company expense |
| Airline | Resource company pays real $250 crew journey; airline route/service pays pilot $200 and retains $50 margin, customer loses $250 |
| Persistence | Reopen versioned local economy and career stores; exact ledger, company/services, aircraft and completed project retained |

This is not a fully automated native MSFS session or a single UI click-through of every step. Synthetic adapters supply positions, payload profiles/readback and clocks. The construction CargoJourney test deliberately uses the common synthetic payload adapter while selecting a C152 GUID; it does not qualify C152 native stations. Rental exposure is injected rather than measured by native SimConnect. Survey is dry-run; compilation/install are tested separately in existing dry-run/WPF workflows. No new avatar or SDK qualification is inferred.

`PlayableAlphaTests` retains four career origins, two-hour wages, cross-career demand, C152/PA28/Caravan/Vision Jet categories, market/access, rental billing/debt/refund and persistence. `EnterpriseReliabilityTests` adds capital conservation/idempotence, insufficient/reserved funds, company purchases, route-without-demand, backed passenger budgets, salary/gross fee refusal, partial/interrupted construction, expansion and legacy camp migration. Existing cargo/passenger/offshore suites retain interrupted flight, partial writes, readback conflicts, cancellation, restart, identity changes and duplicate settlement coverage. New Offshore tests check independent fixed payment, separation from employment monitor and rental commitment through settlement.

## Exact local verification and preserved failures

PowerShell 7, pinned .NET SDK 8.0.424. Entry point configures `.tools/home` and `.tools/nuget`:

```powershell
./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-alpha-complete-07
```

Source was the implementation committed as `d16cf60`: 1,014 / 0 / 0, Release, zero warnings/errors. `.ci-output-alpha-complete-05` had 1,012 / 0 / 0; `-06` 1,013 / 0 / 0 before additional independent-observation isolation coverage. Focused observation run `-02`: 28 / 0 / 0; initial `-01` rejected an invalid zero-hourly-rate test listing, corrected to a valid positive rate. Earlier continuation failures and fixes remain in ignored local logs and the handoff: Safari tip expectations, reused fuel recovery fixture, missing construction supply stock and revised pilot-responsibility airport policy. Missing/moved/ambiguous endpoint, identity/station/readback/proof assertions remain enforced. No tests skipped to obtain success.

Hosted [run116](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46402892257) on runtime `2720463` passed 1,012 regression tests and guards, then failed new SiteUiSmoke because its fixture used `Single()` on a legitimate mixed-source passenger board. The selector now identifies its company request; failure diagnostics retained as artifact15371111767 (SHA256 `1e35e1d33811989f31c891b3f29ac8f5cdbf75f709ecc23720c5a4e58c77e015`). LoadingWpfSmoke passed. Packaging was correctly skipped; this failed run is not a release candidate.

## Earlier alpha.1 hosted verification (superseded)

[Windows CI run120](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46426706722) PASSED: SDK8.0.424, Release0 warnings/errors, regression **1014 passed /0 failed /0 skipped**, nine verification guards, **LoadingWpfSmoke and SiteUiSmoke**, historical Offshore CLI review, self-contained win-x64 publishing, package verification and all uploads. Commands: `./scripts/Invoke-Verification.ps1 -Stage BuildTest -DotnetPath dotnet`, `pwsh -NoProfile -File ./scripts/Test-VerificationGuards.ps1`, the same verification entry point `-Stage Smoke`, then `-Stage Package`; exact CLI assertions are in `.github/workflows/windows-ci.yml`. Clean regression/smoke/package receipts identify the tested merge above. TRX counters inspected independently; both WPF stderr files are empty. No pending check applies to this runtime.

[Windows build artifact15380479035](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46426706722/artifacts/15380479035), ZIP SHA256 `39f81c5d289e20dbe6038001d5b31f3a8eed30180dc6e1eb62415021445c8364`; executable SHA256 `4e6175430171a7ca9ccaa257d82a134ce72bcb50eada9834faa9aa35dc5dd9c5`. Downloaded archive digest and **all11internal file hashes** matched without execution. [Diagnostics15380738526](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46426706722/artifacts/15380738526), SHA256 `f92b9dfc1388721bbe0c2dfaed5297c59edbeb24c885ad988931b28660c32081`, also matched. Actions artifacts expire2026-12-07; durable draft-retention details follow below.

Actual hosted UI screenshots reviewed: [companies](../evidence/playable-alpha/companies.png), [construction](../evidence/playable-alpha/construction.png), [independent passengers](../evidence/playable-alpha/independent-passengers.png), [market](../evidence/playable-alpha/market.png). Selected account/project labels visibly render, completed materials display as consumed, descriptions wrap and pages scroll. Companyless operation selector is empty until an operation exists. The market screenshot uses a synthetic $100 smoke deposit; production remains$600. Passenger screenshot is a synthetic station fixture, not live aircraft acceptance.

Run117 also preserved an actual cargo parent-lock failure after cancellation integration; fixed without removing its assertion. Run118 was superseded/cancelled. [Run119](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46425945354) passed the complete pipeline on2953041, but screenshot review exposed blank selectors despite selected-value checks. Finalcf410c0 switches selected-object binding and requires visible names, as now passed in run120. A stale local merge-ref fetch was refused as non-fast-forward; a new run120-specific read-only ref was fetched and its tree matched the runtime. No force push or merge was performed.

Latest local command `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-alpha-complete-11`:1014/0/0, zero warnings/errors; source2953041 plus the exact UI changes committedcf410c0. Later evidence/documentation commits do not change the retained tested runtime.

## Persistence and financial authority

Economy schema19 appends companies, routes, service allocations, declared airports, construction enrollment/projects/orders and financial/inventory receipt kinds. Schema17/18 cancellation/refresh fields from relevant branch work remain understood. Defaults retain prior saves; corrupt/future documents are preserved/refused. Fleet stays schema2, career schema3. No private configuration or generated distribution is committed.

Ledger remains authoritative. No separate mutable company balance cache. Existing camps migrate to zero-opening company accounts without copying personal money or rewriting old inventory/jobs/receipts. Purchases, reservations, service allocation, transport payment and construction stock use the existing atomic economy revision. Physical/fleet projection remains a separate idempotent recovery boundary. Company money cannot spend reserved passenger/logistics/construction budgets. Old unassigned legacy title/model telemetry is never inferred into a physical GUID.

## Balancing assumptions

Central policy records: `AircraftMarketPolicy`, `EnterprisePolicy`, `AirportConstructionPolicy`; regional price formulas remain in the existing demand providers. No configuration/database editing is required for normal play. Rebalancing is a developer policy change, not a claim of real-world valuation.

| Career | Wage including initial tip policy | $600 first deposit | $6,500 used plane, wage-only | Plane + basic strip + company fee, wage-only |
|---|---:|---:|---:|---:|
| Missionary | $400/h | 1.50h | 16.25h | 24.23h |
| Safari | $440/h | 1.36h | 14.77h | 22.02h |
| Industrial | $650/h | 0.92h | 10.00h | 14.91h |
| Offshore | $800/h | 0.75h | 8.13h | 12.11h |

Final column uses $2,840 for a 200×20 dirt strip including ground materials plus $350 founding, before company working capital/rental expenses and excluding independent earnings. Some higher-paying careers reach targets earlier; provisional targets are guidance, not artificial locks. A one-hour $400 cargo contract in the $90/h entry rental nets $310 before other actual costs; review selected-aircraft estimates. Airline revenue comes only from funded requests. Basic materials scale with footprint/paving and building/parking count; expansion quotes full replacement layout. Production fixtures remain explicitly game-scale. Extended-duration human enjoyment/balance has not been demonstrated by accelerated tests.

## Limitations and next priorities

1. Exact-candidate live playtest: native rental time, current cargo UI/recovery, qualified independent passengers, company settlement and scenery installation. Use [manual checklist](playable-alpha-msfs-checklist.md). No combined live acceptance yet.
2. Observe extended play and tune progression/net margins across all four careers. Current construction/production and tip values are initial fixtures; high-wage careers advance faster.
3. Improve demand browsing/service history and resource-operation labels. Worldwide declared coordinates remain manual/unverified; no automatic global traffic generation. Construction expansion is a replacement quote, not a detailed engineering delta. Material purchase is not refunded by cancelling its transport; ground orders complete at ETA and have no cancellation UI.
4. Add deliberate service/route retirement and more guided physical-intent recovery. Unstarted observation acceptance currently requires completing its assignment before releasing the airframe; no new observation cancellation flow. Passenger cancellation only precedes boarding/payload intent.
5. Qualify additional aircraft station profiles and platform operations empirically. H125, helicopter platform personnel/cargo, mixed native passenger/cargo cases, visible passenger models, native failures/maintenance facilities and spawning remain unavailable unless separately documented/qualified. Observation is a patrol, not instrumented industrial surveying. No AI pilots, automation, advanced airline scheduling or multiplayer.

These are release/playtesting boundaries, not assertions that unsupported simulator capabilities now work. Application implementation and synthetic acceptance are complete for the described initial loop; final live acceptance remains explicitly open.

## Earlier checkpoint

The initial cargo-only candidate at `1c374cb` passed [run114](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390890994), 979/0/0, both WPF programs/guards/package. Its evidence remains in Git history and the handoff. This report supersedes its missing company/passenger/construction implementation list without superseding simulator safeguards or prior empirical limitations.

## Earlier alpha.1 retention (superseded; do not publish this candidate)

The exact verified build is retained in [unpublished draft release463401469](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-d311789494b84c4c94a6), proposed tag `v0.2.0-alpha.1-candidate`, target runtimecf410c0. Sign in as the repository owner to access draft assets; drafts are not public releases. The versioned113,510,869-byte Windows ZIP (asset812773889), full synthetic diagnostics (812773705), checksum sidecar, player guide, live checklist and release notes are retained independently of Actions expiry. GitHub's uploaded-asset digests match the independently checked local archives above. The connector has no release-asset operation, so retention used GitHub's authenticated API via the existing git credential helper; no credentials were logged.

To preserve locally, download the Windows ZIP plus candidate-sha256.txt and candidate-diagnostics.zip from that draft and store them together. Verify SHA256 before extracting the complete bundle. To publish later, the owner must review/approve the exact artifact and choose **Publish release** in GitHub; publishing does not merge PR11. No merge or public release publication has occurred. Ordinary play requires no configuration/database editing; local executable/scenario and scenery-installation approval remain separate existing boundaries.

Post-evidence run121 (d9dd539) passed1014 regression/guards, then the visible-company-name smoke assertion found an unrendered selection template. The selected object assertion passed; runtime sources are unchanged from screenshot-verified run120. The smoke fixture now performs an explicit layout/120msdispatcher yield/layout before retaining the visible-name assertion and saves a diagnostic screenshot before it. Failure diagnostics15383910347 are preserved. This changes test rendering synchronization only; hosted follow-up is required and will be recorded in PR11. The retained runtime and published source application files are unchanged.

Correction to the timing diagnosis: run122 also failed after the explicit layout wait. Its pre-assert screenshot confirms an intermittent blank selected label. The application now keeps reference-stable observable company/project display rows and updates their state in place instead of replacing the selected immutable item/list during each treasury refresh. The smoke retains visible-name assertions and adds repeated actual deposit/withdraw cycles with conservation checks. This advances the candidate to0.2.0-alpha.2; the alpha.1 artifact above remains historical and must not be mistaken for the final candidate. Final runtime verification/retention follows in PR11.

## Final alpha.2 durable retention

**Use this candidate:** [unpublished draft release463419886](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-8366185d18b47ca6b8bd), proposed tag`v0.2.0-alpha.2-candidate`, target7d2aa695ef1309b7abc1f34883ae5d4dae8eb6ae. Owner login required for draft assets. Windows ZIP asset812827619 (113,510,141bytes), synthetic diagnostics812827422, checksum sidecar, player guide, MSFS checklist and release notes are retained independently of Actions expiry. Uploaded digests match the independently verified run123 archives above. The earlier alpha.1 draft is explicitly labelled superseded; its history/assets were preserved.

For a local archive, download the versioned alpha.2 ZIP plus checksums/diagnostics from this draft and store them together. Verify SHA256, extract the complete bundle and review the exact-artifact/scenario policy before running. For later public release, the owner can review this candidate and explicitly choose Publish release; this does not merge PR11. No merge/public publication has occurred. Application/simulator/scenery approval boundaries remain unchanged.

## Current alpha.3 durable retention

Use [unpublished alpha.3 draft478006191](https://github.com/MoneyWithMatt/frontier-pilot/releases/tag/untagged-ce7cf3f79a6b4a862acb), proposedv0.2.0-alpha.3-candidate, exact runtime73b147f. Windows asset864851968 and synthetic diagnostics864851779 have server digests matching the independently verified run126 archives; checksum/guide/checklist/notes also retained beyond Actions expiry. Alpha.2 draft is marked Superseded, remains unpublished and its assets are preserved. Owner login needed for drafts; no merge or public release publication. Installed local candidate is the exact verified Windows asset, not a local rebuild. Local source applications/saves were not run or modified by the deployment operation.
