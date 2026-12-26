# Feature: cargo selector repair and career flight desk

Status: playtest follow-up requested by Matt.

## Objective

Open the dispatch manifest reliably with an assigned aircraft. Give a returning player a useful first screen with actual work, career identity, earnings and a next objective.

## Gameplay behavior

Reuse the Career Hub read-only label repair and its approach to projecting job data. Preserve established alpha navigation and specialist screens. Present an optional shortcut to existing work, with active commitments first. A financial goal is a suggestion, never a new unlock rule.

## Acceptance criteria

- Open the manifest and its dropdown from a populated career without losing the selected aircraft.
- Reach the original job and handling screens from the career landing page.
- Show actual funds, employer, pay and assignment status. Preserve setup, site editing and existing jobs.

## Non-goals

No new pay, ranks, scheduler, simulator actions, job acceptance rules, save fields or qualification changes.

## Relevant existing systems

Career Hub branch 832eed9 and 21b1f78, MainWindow, CargoJourneyControl, existing job view models and economy ledger.

## Persistence implications

Read existing records only. Navigation and sorting do not reserve jobs, move an aircraft or modify inventory.

## Required tests

Binding guard, populated hosted WPF manifest and career journey, projection tests and full Windows regression.

## Simulator testing requirements

Hosted synthetic checks only. Live payload and flight acceptance remain separate.

## Open design decisions

Test the landing page with the player before replacing specialist screens.
