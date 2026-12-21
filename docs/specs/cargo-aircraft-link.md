# Cargo aircraft confirmation

## Objective

Resolve a playtest blocker when a confirmed company type has more than one exact MSFS title. The player should be able to keep a proposed load while confirming the selected fleet aircraft.

## Gameplay and acceptance

Cargo shows the mismatch before preparing a new plan. A separate review names the simulator title, model, previous link and selected registration. Declining changes nothing. Confirming must recheck the same selection, live aircraft object and identity, current type authority, fresh stopped observation and recorded location. Wait for Fleet's ground observation before enabling the plan. Preserve both station choices and existing links.

## Systems and persistence

Reuse AircraftFleetViewModel binding and CargoJourneyViewModel. A confirmed link uses the same unverified package designation as the initial company allocation. No schema change. No inferred ownership, relocation, manifest transfer, dispatch assignment, simulator write, or flight proof from linking. Legacy registration still uses Fleet. Existing outside and cockpit safeguards remain in force.

## Verification

EmployerFleetTests exercise a two-consignment simulated load, retained links, rejected stale reviews and selection changes. SiteUiSmoke checks the visible recovery action and subsequent plan readiness. The manual MSFS checklist covers the native confirmation dialog and real payload.
