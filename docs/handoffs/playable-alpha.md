# Handoff: playable-alpha

- Approved specification: `docs/specs/playable-alpha.md`, Matt's 2026-11-30 implementation request (full scope remains authoritative).
- Branch / PR: `codex/playable-alpha`, PR pending.
- Last implementation/validation commit: base `d5d4f23` plus dirty implementation; update after commit/CI.
- Uncommitted/local-only changes: market/freelance integration, tests, new WPF smoke and documentation. Original `.local-evidence/` preserved, never staged.
- Status: in progress; partial implementation, full milestone not achieved.

## Completed work
Read architecture/testing/roadmap, relevant domain source and open PRs. Isolated branch preserves combined #3/#6/#7/#8/#10 work. Implemented market, purchase/rental/access/billing, freelance cargo/demand integration, capacity/compensation guards and existing funded operation self-delivery. See `docs/playable-alpha-acceptance.md` and player guide.

## Remaining work
Hosted smoke/package verification; then the prioritized missing full-milestone work in acceptance report (generic companies/airlines, freelance passenger/specialist jobs, financed construction, unified production-path acceptance/live qualification).

## Tests and evidence
Local full Release `.ci-output-alpha-04`: 977 passed / 0 failed / 0 skipped, zero warnings/errors. Focused `-05`: 7/0/0. Dirty source at `d5d4f23`. Exact commands and preserved failures in acceptance report. New WPF smoke not executed locally; use hosted Windows. No new live MSFS acceptance, installation, payload/fault/position control or personal-save mutation.

## Blockers and human input
No routine product decision required. Exact new executable/live scenario permission remains separate from requested hosted build; do not run new published artifacts locally. Do not merge without approval. Existing unverified simulator capabilities stay gated and do not block independent source work.

## Exact next steps
1. Commit/push only task source/tests/docs; create one draft PR to master, without merging existing PRs.
2. Inspect hosted Windows CI; preserve failures and repair without skipping assertions. Inspect screenshot/receipts and link the exact downloadable build.
3. Continue remaining scope; keep the PR/handoff current and never advertise the full alpha as complete on this partial path.
