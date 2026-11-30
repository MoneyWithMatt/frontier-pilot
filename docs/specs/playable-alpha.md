# Feature: Playable alpha career and business progression

Status: Approved
Approved by / date: Matt's implementation request, 2026-11-30.

## Objective
Connect employed flying, independent aircraft access, freelance contracts and existing player operations into persistent progression.

## Completion continuation — approved 2026-11-30
Matt explicitly requested completion of companies/airlines, separate ledger treasuries and transfers, company fleet purchase/access, funded existing-demand services, independent passengers/observation, airport construction/material delivery and expansion, Safari tips, integrated UX and production-path acceptance. Route creation must not create unlimited demand. Preserve existing simulator qualification, payload, scenery and save guards. Use configurable alpha policies, synthetic tests/hosted WPF and a versioned retained candidate; no merge or release publication is authorized by this task. The earlier slice/non-goals below describe its initial checkpoint, not the limit of this continuation.

## Gameplay behavior
Keep employment while buying/renting independent aircraft. Persist generated listings and agreements in the authoritative economy. Project their GUIDs into the existing physical fleet with idempotent recovery. Employer allocations remain employer property. Freelance cargo uses existing reservations, physical loading, tracker proof and ledger settlement. Existing prospecting production and funded logistics remain the first supported business.

## Acceptance criteria
- Market and independent access survive restart; insufficient/reserved funds cannot be spent twice.
- Rental bills use validated physical-fleet airborne exposure, cumulative rounding and monotonic checkpoints. Unpaid charges block new commitments and return without negative cash.
- Freelance remains visible with an access explanation, and uses existing jobs/loading rather than a new mission engine.
- Salary and individual rewards cannot both apply to a freelance contract.
- Preserve existing saves, physical identity, simulator guards and public-safe evidence.

## Non-goals
No invented passenger configurations, platform qualification, failure/position adapters, AI pilots or new geography restriction. Existing business/airport guards remain authoritative.

## Relevant existing systems
EconomyWorld, EconomyJobBoard, CompanyAircraft, physical fleet, CargoJourney, FlightAttemptTracker, PlayerLogistics and ProspectingOperations.

## Persistence implications
Default-empty market and access records in the versioned economy; immutable ledger receipts. Fleet is a recoverable projection for new market GUIDs only. Never adopt legacy GUIDs or infer ownership.

## Required tests
Atomic purchase/rental, persistence, billing replay/debt, access revocation, dispatch and existing regression; hosted WPF/package checks.

## Simulator testing requirements
Synthetic tests do not qualify a simulator aircraft. Preserve exact binding, location, payload/readback and flight-proof requirements. No local execution approval is implied.

## Open design decisions
Alpha prices/rates and selection are reversible playtesting policy. Unsupported mission categories stay labelled and gated.
