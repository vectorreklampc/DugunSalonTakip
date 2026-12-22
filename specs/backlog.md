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

- **B-1** — Greenfield'de (`check.conf` adımsız) `scripts/check` hiç `CHECK GREEN (full, …)` yazmadığından `scripts/status` In progress spec'i BUILD'den ilerletemiyor; aşama BUILD göründüğü için `scripts/gate` de `triage --review`, `triage --verify` ve `ship`'i reddeder, bu kayıtlar elle yazılır — Source: spec 0001, build ve VERIFY round 1 L-1, round 2 I-1 (`scripts/status:505`, `scripts/check:153`, `scripts/gate:432`, `scripts/gate:470`) — Severity: Low
  — Recommendation: walking-skeleton PLAN'ı check adımlarını devreye alınca kendiliğinden kapanır; ya da status/check greenfield no-op'u tanısın (upstream ANEW) — Deferred by: Adil Uçarmak, 2026-12-22, 0001 kod içermiyor; kanıt `ci` yeşili
- **B-2** — `.claude/hooks/protect-shipped.sh` çalıştırılabilir değil (mode 100644); `.claude/settings.json` onu doğrudan komut olarak çağırdığından shipped spec koruması Linux/macOS'ta büyük olasılıkla çalışmaz (denenmedi), CI doctor `hook not executable` WARN'ı veriyor — Source: spec 0001, VERIFY round 2 L-1 (`.claude/settings.json:18`) — Severity: Low
  — Recommendation: `git update-index --chmod=+x .claude/hooks/protect-shipped.sh`; şablondaki kopya (`adapters/claude-code/`) zaten 100755 — Deferred by: auto, 2026-12-22, `03a36ba` ile gelmiş, 0001'den bağımsız; 0001'in PB-4'ü `.claude/`'a dokunmayı yasaklıyor
- **B-3** — Yerel ve CI .NET SDK'sı farklı feature band'den gelebilir (`global.json` `rollForward: latestFeature`); analyzer uyarıları hata sayıldığından iki ortam farklı sonuç verebilir — Source: spec 0002, plan check round 1 I-2 (`specs/plans/0002-plan.md`) — Severity: Info
  — Recommendation: `latestPatch` düşünülsün ya da CI log'unda `dotnet --version` gösterilsin — Deferred by: auto, 2026-12-22, reviewer önerisi; fark görülürse check kırmızı olur, sessiz kalmaz
