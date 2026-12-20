# Spec 0001 — Şablona ait dosyaların projeden çıkarılması (mini)

- Status: In progress
- Mode: strict
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done
- Sensitive area: none
- Source: chat-2026-12-21-template-files — Codex incelemesi: proje `scripts/adopt` yerine şablon klonlanarak kuruldu; `extensions/vscode` testleri kök `AGENTS.md`'yi şablon sanıyor, CI extension job'ı kırılıyor
- Design: —
- Supersedes: — (shipped spec yok)

## Intent
Proje, ANEW şablonu klonlanarak kuruldu; bu yüzden şablonun kendi geliştirme dosyaları (`.anew-dev/`, `extensions/`, `cli/`, `install.sh`, `CHANGELOG.md`, `LICENSE`, şablon README'leri) ürün reposunda duruyor. `scripts/adopt` bu dosyaları hiçbir projeye taşımaz; bizde kalmaları VS Code extension testlerini (kök `AGENTS.md`'yi şablon örneği olarak okuyorlar: `extensions/vscode/test/bootstrap.test.ts:9`, `setup.test.ts:44`) ve CI'daki extension job'ını kırıyor. Repo, adopt edilmiş bir projenin içeriğine getirilir.

## Changed behavior
- [ ] CB-1 — `git ls-files -- .anew-dev extensions cli install.sh CHANGELOG.md LICENSE README.tr.md` boş çıktı verir.
- [ ] CB-2 — `README.md` projenin README'sidir: ilk satırı `# DugunSalonTakip`, ANEW sürümünü (`.anew-version`) ve kuralların `AGENTS.md`'de olduğunu söyler (`scripts/adopt`'un yazdığı biçim); ANEW şablon README içeriği (`# ANEW — AI Native Engineering Workspace`) yoktur.
- [ ] CB-3 — `.github/workflows/check.yml`'deki `extension` ve `cli` job'larının tüm `hashFiles` koşulları bu repoda false'tur (`extensions/vscode/package.json`, `cli/src/anew.ts`, `.anew-dev/README.md` tracked değil); job'lar adım çalıştırmadan geçer.

## Preserved behavior
- [ ] PB-1 — `./scripts/check` değişiklikten önce ve sonra aynı sonucu verir (exit 0 bekleniyor; önce/sonra çıktısı plan'ın Build evidence'ına yazılır).
- [ ] PB-2 — `./scripts/doctor` değişiklikten sonra, değişiklik öncesinde olmayan hiçbir FAIL/WARN üretmez (özellikle "ANEW base version" ve "an AI tool adapter is installed" OK kalır).
- [ ] PB-3 — `./scripts/ci --base main` içinde değişiklik öncesi yeşil olan her adım (doctor, selftest, check) sonrasında da yeşildir.
- [ ] PB-4 — Diff yalnızca CB-1'deki yolları ve `README.md`'yi içerir; `AGENTS.md`, `CLAUDE.md`, `.claude/`, `.agents/`, `.anew-version`, `docs/`, `workflows/`, `prompts/`, `scripts/`, `adapters/`, `specs/` (bu spec ve planı hariç), `.github/`, `.gitignore`, `.gitattributes` değişmez.

## Out of scope
- `.gitignore`'daki `extensions/vscode/...` satırları ve `docs/commands.md` / `workflows/feature-development.md` içindeki extension/cli referansları — adopt core'unun parçası, olduğu gibi kalır.
- Git geçmişinin ANEW commit'lerinden temizlenmesi ve `upstream` remote'u.
- Projenin lisans seçimi (`LICENSE` kaldırılır; yeni lisans ayrı bir karar).
- `.git` klasörünün sahiplik sorunu (`dubious ownership`) — ayrı ele alınır.
- Şablon testlerinin uyarlanması (Invariant 5 — testler korunur; testler dosyalarıyla birlikte projeden çıkar).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
