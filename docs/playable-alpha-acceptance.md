# Playable alpha implementation and acceptance checkpoint

## Verified candidate — run114

[Windows CI114](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390890994) **PASSED** on runtime head `1c374cbeee97f29ce5e98d338a9ad2b3ce8c8f0c`, clean tested merge `d155a20679e043e53185b8efb90f595300fd9ae4`: **979 passed / 0 failed / 0 skipped**, SDK8.0.424, zero Release warnings/errors, nine verification guards, both WPF smoke programs, CLI historical review, packaging and all uploads. Exact hosted commands are `scripts/Invoke-Verification.ps1 -Stage BuildTest -DotnetPath dotnet`, `pwsh -NoProfile -File scripts/Test-VerificationGuards.ps1`, then `-Stage Smoke` and `-Stage Package` with `-DotnetPath dotnet`.

[Download Windows candidate](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390890994/artifacts/15364455219), 113,426,792-byte ZIP, SHA256 `0b3feb46ace0e2cdc6dcc5740f4efca4971286dd95f3db3707224e22d34f67de`; expires2026-12-07. Extract the bundle; application is `application/FrontierPilot.exe`. Downloaded archive and all11internal file hashes independently matched. Executable SHA256 `99e809fd18dcec63230d1f6bc6a8c56f1572e3cbdcff0c0d274d82fcd5a145c4`. Build manifest/receipts identify the clean merge and say simulator verification not performed. No executable run, installation or local distribution replacement.

[Diagnostics15364170792](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390890994/artifacts/15364170792), ZIP SHA256 `1629b2f381a277aa35801e99b67a31a774e3de96dcd304fdf8c6d4f545980184`, independently matched. TRX confirms979 executed/passed and zero failed/notExecuted; regression/smoke/package receipts clean and matching. Both WPF stderr files empty. Actual market selection/acquisition/return, Freelance enable/revoke and dealer ownership checks passed. Rendered [market](../evidence/playable-alpha/market.png) and [freelance](../evidence/playable-alpha/freelance.png) screenshots reviewed: legible agreement, source labels and contextual guidance; grids retain horizontal scrolling. Screenshots use a synthetic $100 deposit fixture; production remains $600.

This is a verified **partial progression candidate**. The full requested milestone and live acceptance remain incomplete, as listed below. Later documentation-only commits do not change this tested runtime.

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

At the initial local checkpoint, hosted checks were pending; the final run114 results above supersede that pending status. New hosted WPF coverage drives actual market selection/acquisition/return controls, disabled/enabled Freelance state and synthetic dealer-owned fleet projection.

Follow-up `.ci-output-alpha-focused-07` on `602b4db` plus source changes: **9 passed / 0 failed / 0 skipped**, including concurrent acquisition through separate durable stores, physical-fleet counter billing through restart, exact refund/revocation and cross-career freelance access by stable source-company ID. `-06` retains the initial category-versus-company-brand fixture mismatch. Regional jobs now identify their original career company explicitly. Draft [PR11](https://github.com/MoneyWithMatt/frontier-pilot/pull/11) exists; hosted [run112](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390201226) on head `602b4db53c4a7561f6865ebd8b738dad4a46484f`, merge `4c529c732d7955c3668cd757f15ac5eea21c2bc2`, is pending at this checkpoint.

## Remaining milestone work, in priority order

Hosted run112 passed 977/0/0, clean Release build and nine verification guards, then failed the existing employer Fleet WPF assertion because the new overview removed the explicit `Company property` label. Diagnostics artifact15364025017 was downloaded without execution; ZIP SHA256 `51890529cffc9b04589442d8f3a31c506596854403f6cd08d94502566bff1f13` matched. The employer label was restored while retaining separate personal/rental labels; no assertion weakened. The failed run produced no development build. Final fixed-source hosted checks remain required.

1. One production-path acceptance test tying career creation, physical cargo payload, aircraft time billing, actual saved-airport development, owned business and restart together; qualify the exact supported live aircraft and time fields.
2. Generic company/airline establishment, funded passenger/cargo route demand, distinct company treasuries and operational access to company-owned aircraft. The playable business in this slice is the existing Prospecting Camp; it shares the personal treasury.
3. Freelance passenger/safari/medical/industrial/Offshore observation adapters using shared passengers and mission policy. Existing career-specific jobs remain available through their current screens. Unqualified platforms/H125 and unknown passenger configurations remain disabled.
4. Integrate runway development quotes/material requirements with persisted construction. Builder/scenery and operation founding work retain their previous authority but runway plans are not yet financially costed.
5. Improve the airport/aircraft compatibility presentation and contextual navigation. Listings expose type IDs rather than a comprehensive variant catalogue; passenger seats and installation are unknown unless separately evidenced. No installation inference or airport suitability prohibition added.
6. Playtest prices, small job quantities, rental rates, production cadence and progression; Safari tips, broader resource trading and company operating costs remain unfinished.

This is a reviewable alpha-progression candidate, **not completion of Matt's full playable-alpha request**. Compilation, synthetic tests, WPF screenshots and packaging do not confer MSFS gameplay acceptance.
