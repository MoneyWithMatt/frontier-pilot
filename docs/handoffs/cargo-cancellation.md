# Cargo cancellation handoff

## Objective and authority
Matt approved origin unloading and job cancellation. His latest decision supersedes an away-from-origin penalty: **no financial penalty anywhere during playtesting**, because bugs may require cancellation. See [approved specification](../cargo-cancellation.md).

## Branch / source
`codex/cargo-cancellation`, based on `d7332f7` of `codex/namibia-playtesting`. Stacked on existing Career Hub/cargo/passenger/fleet/Namibia development; do not merge dependencies or master automatically. Last validated implementation: **4d1f64f5a820316d231887bbf013e9cc2c1cb11b**. A subsequent documentation-only handoff commit does not change that artifact.

## Completed
- Unload at origin leaves job accepted and cargo reserved; unrelated consignments remain aboard.
- Inline Cancel job / Keep job preview scrolls its confirmation into view.
- Loaded cancellation reuses outside confirmation, cockpit apply, durable intent and retained station readback before terminal economy commit.
- At origin, remaining cargo returns to stock. Elsewhere, origin reservation remainder is released and physically unloaded cargo is abandoned without delivery credit or completion pay. No penalty.
- Cancellation is idempotent across failed writes/restarts. Interrupted unfinished legs are retained as aborted, with no arrival credit; start a new leg for other cargo. Preparing cancellation already aborts an unfinished leg; discarding its unapplied plan does not restore proof.
- Schema 17 adds optional audit/operation/history metadata and aborted timestamps. Older supported documents migrate through existing validation and atomic replacement. Passenger/mixed-load, identity, fuel and unrelated-payload safeguards remain intact.
- Passenger and player-company contract cancellation remain outside this slice.

## Verification — exact implementation
[Hosted Windows CI 44875880218](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/44875880218), clean commit **4d1f64f**, SDK **8.0.424**, Windows hosted runner:
- Release build and xUnit: **1,040 passed / 0 failed / 0 skipped**.
- SiteUiSmoke: **236 PASS assertions**; LoadingWpfSmoke: **7 PASS assertions**. Includes actual return/cancel/keep/apply controls and viewport visibility.
- **9 simulated verification guard scenarios**, synthetic Offshore historical CLI check, self-contained win-x64 Package: passed.
- [Verification artifact 14695743606](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/44875880218/artifacts/14695743606). Inspected `cargo-cancellation-preview.png` and completion screenshot. These are hosted synthetic WPF, not personal-PC or MSFS evidence.

Commands: local `pwsh -NoProfile -File scripts/Invoke-Verification.ps1 -Stage BuildTest -DotnetPath 'C:/Users/mattr/Documents/ChatGPT/Frontier Pilot/.tools/dotnet/dotnet.exe' -OutputDirectory .ci-output-cancel-05` (1,040 / 0 / 0); `dotnet build tests/SiteUiSmoke/SiteUiSmoke.csproj -c Release` with documented caches (0 warnings/errors). Hosted workflow runs verification BuildTest, `scripts/Test-VerificationGuards.ps1`, Smoke, synthetic CLI review and Package. Exact logs/TRX/receipts are in the verification artifact.

Earlier implementation 0f1587e also passed [run 44875574081](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/44875574081): 1,040 / 0 / 0, 235 SiteUiSmoke and 7 LoadingWpfSmoke assertions. Subsequent UI scrolling added one viewport assertion. Preserved local development failures: run 01 assigned null to nonnullable synthetic failure counter; run 03 used a nonexistent test enum; run 04 incorrectly expected byte-identical JSON from the existing schema migration; first WPF compilation used an incorrect catalogue property. Fixed tests check semantic save preservation and retain production guards. Logs remain untracked in `.ci-output-cancel-05`; no personal data committed.

## Development build — installed and launched; live cancellation pending
[Artifact 14695932886](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/44875880218/artifacts/14695932886), exact source **4d1f64f**. Downloaded to untracked `.ci-output-cancel-05/final-development` and verified **all 11 SHA256SUMS entries**.
- ZIP SHA256: `5136E5F7A6B720080F2C395A8025A2C6F23DCF98096102140244C9CC0B71E70D`
- `application/FrontierPilot.exe` SHA256: `A112068A06BF3094120D65AADFC3D366C1D65210540FECA3444092A82844583E`
- Unsigned development build; `build.json` explicitly says simulator verification not performed.

## PR / external blocker
Scoped GitHub `create_pull_request` returned **403 Resource not accessible by integration**. Branch pushed; [prepared PR description](cargo-cancellation-pr-body.md). [Create draft PR targeting master](https://github.com/MoneyWithMatt/frontier-pilot/compare/master...codex/cargo-cancellation?expand=1). No credentials extracted, alternate authenticated API used, repository settings changed or merge performed.

## Personal state and exact next steps
Matt approved exact build 4d1f64f and the stopped C152-at-Eros origin return/cancellation test, retaining unrelated mail. Installed the verified hosted artifact with a hash-checked backup and deployment receipt; launched the approved executable. Schema 17 migration completed through normal application loading. Do not repeat installation or request its approval again.

On 2026-11-23, after a PC restart, MSFS 2024 1.9.24.0 was resumed with the C152 stopped at Eros, engine off. Frontier Pilot recognised the explicit airframe binding. Live readback reported all four payload stations at zero, while the persisted multi-job manifest retained 25 kg (10 and 15 kg on the baggage stations). The current Claims guard correctly blocked operations. No physical unload, cancellation, payment, flight or payload/fuel write was performed during this resumed check. This is live mismatch evidence, not successful cancellation acceptance. Private saves, identities and telemetry remain outside source control.

The multi-job CargoJourneyService has no explicit restore-manifest action. The legacy AircraftLoadingCoordinator restore applies to a separate legacy manifest and must not be used to create duplicate ownership. The native MSFS EFB Flight Planner → Payload & Fuel → Configure exposes individual baggage stations, but its global Load Aircraft action also has fuel/occupant scope. Its displayed fuel planning state differed from the current live readback, so it was not applied. A broader fuel-writing recovery scenario needs additional approval before using that path. No native loading plan was edited.

1. Resolve the missing-weight setup explicitly: obtain approval for native MSFS loading and subsequent fuel restoration/readback, or implement a reviewed, guarded multi-job restoration operation and obtain approval for its exact hosted artifact before local execution. Never silently restore or bypass ownership checks.
2. After real station mass matches the retained manifest, cancel one loaded Dordabis consignment first: the unfinished Dordabis leg must be aborted. Return the other Dordabis consignment at origin, then cancel its now-unloaded job. Retain mail, fuel, unrelated payload, stock and history; award no payment. Do not attempt simple origin return first while the existing leg is active.
3. Verify retained station readbacks, receipts, inventory and idempotence. Cancellation/unloading live acceptance remains pending; remote cancellation needs a separate approved scenario.
4. Create the draft PR when scoped connector permission is available. Leave merging to Matt.

## 2026-11-23 — In-app restoration continuation
Matt approved a Frontier Pilot recovery action so players do not need simulator payload editing. [Specification](../specs/cargo-manifest-recovery.md). Implementation reuses CargoOperation plus existing guarded apply; schema 18 adds restoration flags. No simulator payload/fuel write or new executable launch has occurred during development. The installed approved 4d1f64f remains unchanged.

Automated verification in progress. First local .ci-output-cargo-recovery-01: build 0 warnings/errors, 1,052 pass / 1 fail / 0 skip; station-limit test fixture invalidated its unrelated 80 kg occupant by setting every station limit to 40 kg. Corrected fixture removes those unrelated occupants only in that refusal case; production validation was not weakened. Preserve original logs.

Next: complete local/hosted regression, WPF/screenshots and packaging on exact clean implementation; record artifact/hash and request its local execution approval. Then recover saved station mass using the new production action and resume cancellation. Prior approval for native MSFS recovery remains valid but is unnecessary if in-app recovery succeeds. PR creation remains scoped-connector blocked; no permission bypass.

## Verified recovery build — 2026-11-23
Last validated implementation: **06765d0f5f0fd8860e3b227288ca47dada5c598c** (clean source, SDK 8.0.424). Local command: `pwsh -NoProfile -File scripts/Invoke-Verification.ps1 -Stage BuildTest -DotnetPath 'C:/Users/mattr/Documents/ChatGPT/Frontier Pilot/.tools/dotnet/dotnet.exe' -OutputDirectory .ci-output-cargo-recovery-02`: Release build 0 warnings/errors; **1,054 passed / 0 failed / 0 skipped**. No local SiteUiSmoke or new production executable was run.

[Hosted Windows CI 45149958903](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/45149958903) passed on exact 06765d0: full regression 1,054/0/0, **241 SiteUiSmoke assertions**, **7 LoadingWpfSmoke assertions**, verification guard stage, historical synthetic Offshore CLI review and self-contained Windows packaging. Inspected the hosted cargo-recovery-preview.png: inline station delta, preservation/flight-abort explanation and the real recovery action are readable; mock data is explicitly synthetic, not a live MSFS result.

[Development artifact 14806560643](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/45149958903/artifacts/14806560643), [verification artifact 14806152978](https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/45149958903/artifacts/14806152978). Downloaded into untracked .ci-output-cargo-recovery-02/hosted and verified all **11** SHA256SUMS entries:
- EXE SHA256: `1265FAA9FF537E75652B480BA7C5BE5641272BD20B7B76594829A9B4B3BEF0FE`
- ZIP SHA256: `A655FF2EB822E861C2A720135D06861E967EC4FCA6039CE16C62A83568003AC1`

Matt also approved native MSFS recovery after the preceding handoff, but requested an in-app recovery path. Prefer testing this new path; it needs no fuel write. **Exact new artifact approval remains pending** under AGENTS.md. Installed executable hash remains the approved 4d1f64f hash recorded above; it was not replaced. New schema-18 code ran only against isolated test data. No successful live restore/unload/cancellation claim.

Next concrete action after approval: preserve current personal saves/deployment and hash-checked installation backup; close Frontier Pilot only, install artifact 14806560643, launch the new build, refresh the stopped bound C152 at Eros. Outside/F11: Confirm cargo recovery; board/F11: Apply cargo in cockpit; verify retained station targets and unchanged fuel. Then perform the existing two-Dordabis cancellation/origin-return scenario retaining mail. The recovery will already have aborted the unfinished leg. Do not re-run native Load Aircraft or change fuel as part of this preferred scenario.

PR creation reattempt returned the same scoped connector **403 Resource not accessible by integration**. No draft PR was created, credentials extracted, repository permissions changed or alternate authenticated API used. Branch pushed; prepared PR description updated. Human merge approval remains required.
