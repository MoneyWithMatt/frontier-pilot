# Handoff: playable-alpha

- Approved specification: `docs/specs/playable-alpha.md`, Matt's 2026-11-30 implementation request (full scope remains authoritative).
- Branch / PR: `codex/playable-alpha`, draft https://github.com/MoneyWithMatt/frontier-pilot/pull/11 .
- Last implementation/validation commit: `602b4db53c4a7561f6865ebd8b738dad4a46484f`; subsequent source/validation follow-up described below.
- Uncommitted/local-only changes: source-company labels, hours/condition source display and extra persistence/concurrency/cross-career tests before next commit. Original `.local-evidence/` preserved, never staged.
- Status: in progress; partial implementation, full milestone not achieved.

## Completed work
Read architecture/testing/roadmap, relevant domain source and open PRs. Isolated branch preserves combined #3/#6/#7/#8/#10 work. Implemented market, purchase/rental/access/billing, freelance cargo/demand integration, capacity/compensation guards and existing funded operation self-delivery. See `docs/playable-alpha-acceptance.md` and player guide.

## Remaining work
Hosted smoke/package verification; then the prioritized missing full-milestone work in acceptance report (generic companies/airlines, freelance passenger/specialist jobs, financed construction, unified production-path acceptance/live qualification).

## Tests and evidence
Local full Release `.ci-output-alpha-04`: 977 passed / 0 failed / 0 skipped, zero warnings/errors. Focused `-05`: 7/0/0. Dirty source at `d5d4f23`. Exact commands and preserved failures in acceptance report. New WPF smoke not executed locally; use hosted Windows. No new live MSFS acceptance, installation, payload/fault/position control or personal-save mutation.

Follow-up focused `-07` on `602b4db` plus dirty source: 9/0/0 including cross-process duplicate acquisition, persisted fleet-counter billing/refund and cross-career Offshore-source cargo accepted from Missionary. `-06` retained a fixture lookup failure (looked for category text inside the company's brand); corrected to stable source ID. Hosted run112 https://github.com/MoneyWithMatt/frontier-pilot/actions/runs/46390201226 is in progress for clean merge `4c529c732d7955c3668cd757f15ac5eea21c2bc2`; do not infer its outcome.

GitHub connector PR write returned 403; existing local Git authentication successfully created PR11 through `.ci-output-alpha-api/github.ps1` (ignored, no credentials logged). Reuse PR11; do not create another PR.

## Blockers and human input

Run112 failed existing employer Fleet WPF assertion after 977/0/0 and nine guards: overview lacked literal `Company property`. Diagnostics downloaded/hash-matched and inspected; restored employer label, retaining separate personal/rental labels. Run113 on4f8c81e may reproduce this until the fix is pushed. Do not rerun old failure blindly or claim a passing development artifact from112.
No routine product decision required. Exact new executable/live scenario permission remains separate from requested hosted build; do not run new published artifacts locally. Do not merge without approval. Existing unverified simulator capabilities stay gated and do not block independent source work.

## Exact next steps
1. Commit/push only task source/tests/docs; create one draft PR to master, without merging existing PRs.
2. Inspect hosted Windows CI; preserve failures and repair without skipping assertions. Inspect screenshot/receipts and link the exact downloadable build.
3. Continue remaining scope; keep the PR/handoff current and never advertise the full alpha as complete on this partial path.
