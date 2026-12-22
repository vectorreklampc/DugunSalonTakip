# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Greenfield'de (`check.conf` adımsız) `scripts/check` hiç `CHECK GREEN (full, …)` yazmadığından `scripts/status` In progress spec'i BUILD'den ilerletemiyor — Source: spec 0001, build (`scripts/status:505`, `scripts/check:153`) — Severity: Low
  — Recommendation: walking-skeleton PLAN'ı check adımlarını devreye alınca kendiliğinden kapanır; ya da status/check greenfield no-op'u tanısın (upstream ANEW) — Deferred by: Adil Uçarmak, 2026-12-22, 0001 kod içermiyor; kanıt `ci` yeşili
