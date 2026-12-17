# Feature: airport-cache schema compatibility repair

Status: Approved bug repair
Approved by/date: Matt's playtest startup-error report, 2026-12-11.

## Objective
Allow the existing alpha career to open when its simulator-airport cache was written by the earlier airport-review implementation (6c03807), rather than blocking startup on the known Conflicts field.

## Gameplay behavior
Load schema1 without Conflicts and schema2 with saved conflicts. Preserve technical identity/coordinate warnings and original route coordinates; ambiguous/changed facilities still cannot silently become eligible. Subjective runway reports remain advisory.

## Acceptance criteria
- DestinationReviewStore and the actual MainWindow career-startup path accept a valid schema2 cache without rewriting it.
- Existing conflicts and original routes survive later scans. New identity ambiguity/coordinate changes remain latched.
- Malformed/null/duplicate conflict records, unsupported schema versions and unknown JSON members are refused without replacing the original file.
- No personal-save JSON editing, clearing/rebuilding the user's cache or career deletion is required.

## Non-goals
No new curated data, changed airport suitability policy, simulator qualification, scenery/payload operation or unrelated donor-branch merge.

## Relevant existing systems
SimulatorAirportStore, SimulatorAirportCache, DestinationReviewStore and EmployerDestinationCatalogue. Reuse the existing prior-branch SavedAirportConflict wire shape.

## Persistence implications
Read schema1/2; new completed scans write schema2 and retain conflicts. Missing conflicts default empty only for legacy documents. Strict unknown-member handling, file size/link checks, atomic writes and original route coordinates remain.

## Required tests
Focused cache migrations/roundtrip/rejection, full regression and hosted WPF startup with synthetic schema2 fixture. Personal data stays local.

## Simulator testing requirements
None for the reader repair. Updated executable still needs exact-artifact launch approval; synthetic startup is not live MSFS acceptance.

## Open design decisions
None.

## Alpha.4 correction for the second startup error

Alpha.3 understood Conflicts but validated every airport against only the current 53 research rows. The schema 2 writer at 6c03807 also called CuratedNamibiaDestinations.Extend. Accept its eleven additional identifiers for reading scan rows, retained routes and conflicts in schema 2. Keep the current catalogue authoritative for new scans and offers. Reject unrelated identifiers, invalid coordinates, malformed records and unsupported schemas. Do not clear technical warnings or change any airport approval, tracking or flight qualification rule.

Regression must include an extended identifier in the actual synthetic WPF startup fixture and cover all eleven in the workflow tests. An isolated, private copy can reproduce the old failure and verify startup services. No save data or logs from that copy belong in the repository.
