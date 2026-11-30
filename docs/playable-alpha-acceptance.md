# Playable alpha 0.2 — integrated acceptance report

## Current outcome

The continuation on `codex/playable-alpha`, [draft PR11](https://github.com/MoneyWithMatt/frontier-pilot/pull/11), connects personal/company money, company aircraft, airlines over funded demand, independent physical passenger handling, observation contracts and staged airport construction to the existing cargo/economy/scenery systems. The full progression has automated synthetic acceptance. Live simulator acceptance of this combined candidate remains pending; this report does not certify native aircraft configurations or passenger visuals.

Runtime checkpoint: `d16cf60` (2026-11-30). Local complete Release check: 1,014 passed, 0 failed, 0 skipped; zero build warnings/errors. Hosted final run, artifact, screenshots and retention receipts are recorded below when verified. No newly modified executable, WPF program, Package Tool or simulator was run locally.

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
