# Playable alpha implementation and acceptance checkpoint

## Delivered slice

Built on `origin/codex/offshore-missions` (`d5d4f23`), preserving the combined unmerged shared-passenger, employer-fleet, multi-stop cargo, guided loading and Offshore implementation. Review found open PRs #3–#10; none was merged or altered. `master` remains `d5ff516`. Original `.local-evidence/` is untracked and preserved.

Added a persistent generated new/used/hourly-rental market using the existing type catalogue, atomic acquisition/financial entries, independent GUID access, idempotent physical-fleet projection, cumulative rental billing/refunds/debt, visible gated Freelance navigation, existing-demand providers, per-job compensation/planning and shared existing dispatch/loading/proof. Player-operation logistics remain funded by existing reservations and cargo value accounting. Founding now checks unreserved rather than total cash. Completed historical legacy attempts cannot be rewritten by later flights with coincident batch timestamps.

Economy schema 15 adds default-empty `AircraftListings` and `IndependentAircraft`, optional job `IndependentAirframeId` and appended financial kinds. Old saves retain their balances/history. Fleet stays schema 2. New market identities are projected by exact GUID; existing records must match owner/type or writes fail. No legacy identity is adopted, no native setter added.

## Automated acceptance

`PlayableAlphaTests` uses synthetic flight observations through the real tracker, existing economy transitions and temporary stores. Four starting careers prove two-hour wages, a $600 rental, independent access without resignation, dealer ownership and duplicate acquisition protection; categories include C152, PA-28, Caravan and Vision Jet. The longer Missionary/C152 journey earns a rental at two hours, completes a freelance cargo contract, bills/replays rental time, returns it, earns more salaried funds, purchases the default $6,500 used aircraft, founds a synthetic airport-linked camp, consumes resources, posts and personally flies a funded import, then reopens the economy with inventory, net cost and history intact.

Boundaries: the new journey uses the tracker's existing simulated-load test interface. Existing CargoJourney and passenger suites cover synthetic physical readback separately. The candidate does **not yet have one automated 17-step scenario driving new-career UI, native physical payload, real saved-airport construction and all business categories together**. Site presence/candidate in the new domain test is explicitly synthetic. Rental exposure is supplied as a synthetic observed counter; actual native time/pause qualification remains separate. No live acceptance is inferred.

Local checks (SDK 8.0.424, Release, `d5d4f23` plus dirty implementation):

- `./scripts/Invoke-Verification.ps1 -Stage BuildTest -OutputDirectory .ci-output-alpha-02`: 970 passed, 0 failed/skipped; zero build warnings/errors.
- Same command, output `.ci-output-alpha-03`: 970/0/0 after UI integration.
- Same command, output `.ci-output-alpha-04`: 977/0/0, zero warnings/errors.
- Focused command: `.tools/dotnet/dotnet.exe test tests/Tests/FrontierAirportBuilder.Tests.csproj -c Release --filter FullyQualifiedName~PlayableAlphaTests --logger 'trx;LogFileName=alpha.trx' --results-directory .ci-output-alpha-focused-05`, with `DOTNET_CLI_HOME=.tools/home`, `NUGET_PACKAGES=.tools/nuget`: 7/0/0.
- Earlier focused failures are retained in `.ci-output-alpha-focused` and `-02` through `-04`: invalid billing ID separator (fixed), missing/different replay evidence in the fixture (corrected to persisted receipt), real/test clock mismatch (injectable market clock), and terminal attempt included in a later batch (runtime protection fixed). No assertion weakened or skipped.
- Initial sandbox build/restore failed without useful diagnostics; elevated verification above succeeded. No local WPF or published executable was run.

Final clean-source hosted regression, WPF smoke, screenshot review and downloadable artifact are pending at this checkpoint. New hosted WPF coverage drives actual market selection/acquisition/return controls, disabled/enabled Freelance state and synthetic dealer-owned fleet projection. Hosted checks must pass before claiming verified application smoke results.

## Remaining milestone work, in priority order

1. One production-path acceptance test tying career creation, physical cargo payload, aircraft time billing, actual saved-airport development, owned business and restart together; qualify the exact supported live aircraft and time fields.
2. Generic company/airline establishment, funded passenger/cargo route demand, distinct company treasuries and operational access to company-owned aircraft. The playable business in this slice is the existing Prospecting Camp; it shares the personal treasury.
3. Freelance passenger/safari/medical/industrial/Offshore observation adapters using shared passengers and mission policy. Existing career-specific jobs remain available through their current screens. Unqualified platforms/H125 and unknown passenger configurations remain disabled.
4. Integrate runway development quotes/material requirements with persisted construction. Builder/scenery and operation founding work retain their previous authority but runway plans are not yet financially costed.
5. Improve the airport/aircraft compatibility presentation and contextual navigation. Listings expose type IDs rather than a comprehensive variant catalogue; passenger seats and installation are unknown unless separately evidenced. No installation inference or airport suitability prohibition added.
6. Playtest prices, small job quantities, rental rates, production cadence and progression; Safari tips, broader resource trading and company operating costs remain unfinished.

This is a reviewable alpha-progression candidate, **not completion of Matt's full playable-alpha request**. Compilation, synthetic tests, WPF screenshots and packaging do not confer MSFS gameplay acceptance.
