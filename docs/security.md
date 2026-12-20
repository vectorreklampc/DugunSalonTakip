# Security

> Security baseline for every plan, implementation, review, and verification.

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Production traffic uses HTTPS/TLS. Backups are protected and their restoration procedure is periodically exercised; a successful backup job alone is not proof of recoverability.

## Input & output
Validate all untrusted input at the API boundary; use framework encoding for output. Return safe, localized errors without stack traces, SQL details, secrets, or cross-tenant data.

## AuthN / AuthZ
Require authenticated users and default-deny authorization. Enforce permissions server-side for every operation. Derive tenant context from a verified user membership, never trust a client-selected tenant ID alone, and scope every read/write to that tenant. Keep payment entry separate from any future payment-card integration; do not store card data. Record auditable changes to personal and financial data.

## Dependencies
Prefer platform capabilities and existing dependencies. A new package needs a spec/plan rationale and review for license, maintenance, security advisories, and data handling; do not add a package for trivial glue.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
