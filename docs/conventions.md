# Conventions

> Binding project conventions: each rule is enforced by tooling when available or checked in review.

## Language
- Chat language (interviews, sessions): Turkish (`tr`).
- Document language (docs/, specs, plans, ADRs, review and verify reports): Turkish (`tr`).
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: English.
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.

## Language & framework versions
.NET 10 LTS / ASP.NET Core; PostgreSQL 18; React 19.3; TypeScript 7.1; Node.js 24 LTS; Vite. Backend tests: xUnit. Web component tests: Vitest + Testing Library. Keep supported patch versions current; pin exact dependencies in project manifests/lockfiles.

## Naming
Types and methods use descriptive English names; tests name behavior. Branch/commit conventions are in `docs/git.md`.

## Error handling
Validate at API boundaries and return stable, localized field errors. Do not expose stack traces, secrets, or other tenants' data to clients. Logs must avoid secrets and unnecessary personal data.

## Data rules
Money uses exact decimal values and an explicit currency code, never binary floating point. Event date/time is interpreted in the venue's configured time zone. Tenant ownership is established from authenticated membership. Financial and personal-data changes leave an audit trail.

## Known traps
- An in-memory availability check alone races under concurrent bookings — enforce the invariant atomically at the server/data boundary and test concurrent requests.
- UTC conversion can shift a venue's intended local event time — retain the venue time-zone context and test boundaries.
- Floating-point money can round — use decimal arithmetic and explicit currency.
- Turkish `İ` and `ı` do not lower-case to `i` (`ToLowerInvariant`, SQL `lower`), so one email gets two spellings — compare emails only through Domain's `EmailAddress`.
- PostgreSQL 18 images keep their data under `/var/lib/postgresql/18/docker` — mount the volume at `/var/lib/postgresql`, not at the older `/var/lib/postgresql/data`.
- A request is authenticated before its body arrives, so the session may end in between — re-check the session inside the transaction that changes credentials.

## Enforced by tooling
`scripts/check` turns red on:
- **Compiler and analyzers** — nullable warnings and the .NET `latest-recommended` analyzers are errors (`Directory.Build.props`); TypeScript runs in `strict` mode. NuGet security advisories (NU1901–NU1904) stay warnings.
- **Exact versions** — `Directory.Packages.props`, `packages.lock.json` and `package-lock.json`; CI restores in locked mode.
- **Forbidden dependencies** (`docs/architecture.md`, the first four) — `tests/backend/ArchitectureTests.cs` and `src/web/tests/architecture.test.ts`. The third covers the operator's tool too, and keeps account administration out of the API. The fifth, tenant context, is enforced with the membership spec.
- **Default-deny access** — `tests/backend/AccessTests.cs`.
