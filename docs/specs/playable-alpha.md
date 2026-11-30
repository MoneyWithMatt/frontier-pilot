# Feature: Playable alpha career and business progression

Status: Approved
Approved by / date: Matt's implementation request, 2026-11-30.

## Objective
Connect employed flying, independent aircraft access, freelance contracts and existing player operations into persistent progression.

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
