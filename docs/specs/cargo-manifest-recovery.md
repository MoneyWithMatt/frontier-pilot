# Feature: Restore saved multi-job cargo

Status: Approved
Approved by: Matt, 2026-11-23: users must be able to recover this situation through Frontier Pilot.

## Objective
Recover a committed cargo manifest after MSFS resets the aircraft payload, using the existing Load Manager rather than simulator editing or personal-save changes.

## Gameplay behavior
A payload mismatch shows an inline recovery explanation and per-owned-station actual → saved target preview. Confirm cargo recovery while walking near the stopped, bound aircraft at the last committed cargo stop; board that aircraft and Apply cargo in cockpit. The normal retained station/gross readback confirms recovery. Nothing restores automatically.

Only stations currently matching their saved unrelated baseline or committed target can recover. Ambiguous intermediate/manual weights, missing unrelated baseline, incompatible identities/layouts, reported station limits, and mixed passenger custody remain blocked. Other stations retain their current live payload. Fuel is never written. No MTOW/CG/performance refusal is added.

An unfinished leg is retained as aborted when recovery is prepared, without arrival or pay credit; completed legs remain unchanged. Prepare a fresh leg for remaining cargo. Pending operations must be resolved before another recovery. Retries use absolute persisted targets rather than adding weight again.

## Acceptance criteria
- Restore saved mass without changing cargo quantities, reservations, jobs, inventories, financial balances or settlement.
- Save intent before any write; read back immediately and after retention before recording success.
- Preserve unrelated payload/fuel; reject conflicts, aircraft changes and unsupported station limits.
- Recover across restart/partial writes and refuse duplicate mass application.
- Expose the action in the production Load Manager with a clear preview, pending manifest and recovery receipt.

## Non-goals
No missing-cargo disposal, manual-change adoption, fuel restoration, mixed carriage activation, remote arrival inference or new mission/economy rules.

## Relevant existing systems
CargoJourneyService, CargoOperation/Kernel, CargoJourneyViewModel/Control, guarded shared payload adapter/lease and existing outside/cockpit authorization.

## Persistence implications
Economy schema 18 adds optional recovery intent/receipt flags. Schema 17 and older manifests retain their cargo, stock and financial history through existing versioned migration. Older builds must preserve/refuse schema 18 rather than interpreting recovery as a normal cargo transfer.

## Required tests
Multi-job restoration; unrelated occupants and stock/pay preservation; partial writes/restart/idempotence; retained reset/fuel drift; manual conflicts; aircraft/location/layout/limit refusal; outside/cockpit authorization; passenger conflict; tampered intent; prior-save compatibility; actual WPF recovery controls/screenshots.

## Simulator testing requirements
Exact-artifact approval remains required before running the new build locally. Stopped C152 at Eros: recover recorded baggage mass through Frontier Pilot, confirm retained payload and unchanged fuel, then resume the already-approved Dordabis return/cancellation while keeping mail. Automated mocks/WPF cannot qualify real recovery. No flight/scenery/fault operation.

## Open design decisions
None for this conservative recovery slice. Arbitrary manual payload reconciliation remains explicitly blocked.
