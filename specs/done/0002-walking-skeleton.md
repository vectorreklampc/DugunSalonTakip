# Spec 0002 — Walking skeleton: ilk çalışan uygulama iskeleti

- Status: Shipped
- Mode: strict
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done
- Sensitive area: none

## Intent
Geliştirme ekibi, ilk iş özelliğinden (salon, rezervasyon, ödeme) önce uçtan uca çalışan en küçük uygulamayı istiyor. Kullanıcı tarayıcıda Türkçe bir sayfa açar ve sistemin çalışıp çalışmadığını görür; bu bilgi web arayüzü, sunucu ve veritabanından geçerek gelir. Bu işten sonra `scripts/check` boş geçmez: derleme, test veya mimari sınır bozulursa kırmızı olur ve sonraki her özellik bu zemine eklenir. Bu işte iş verisi, kullanıcı girişi, kiracı yönetimi ve canlı ortama kurulum yapılmaz.

## Requirements
1. **Sistem durumu.** Kullanıcı sistemin durumunu tek sayfada görür. Sonuç her kontrolde veritabanından alınan gerçek bir yanıta dayanır; önceki sonuç tekrar gösterilmez.
2. **Hatanın yeri.** Sistem çalışmıyorsa sayfa, veritabanına mı yoksa sunucuya mı ulaşılamadığını ayırır.
   - Kullanıcı en geç 5 saniyede bir sonuç görür; bu sürede sunucudan yanıt gelmezse sonuç "sunucuya ulaşılamıyor" olur.
   - Sunucu ayaktayken veritabanı 3 saniye içinde yanıt vermezse sonuç "veritabanına ulaşılamıyor" olur.
   - Sunucunun beklenmeyen veya bozuk yanıtı "sunucuya ulaşılamıyor" sayılır; hiçbir zaman "çalışıyor" sayılmaz.
3. **Yeniden deneme.** Hata durumunda kullanıcı kontrolü kendisi yeniden başlatır; sayfa kendiliğinden yenilenmez.
   - Kontrol sürerken "Tekrar dene" görünmez; aynı sayfada aynı anda iki kontrol başlatılamaz.
4. **Erişim.** Sistem durumu girişsiz görülebilen tek sunucu bilgisidir. Hangi katmanın yanıt vermediği dışında ayrıntı (sürüm, sunucu adı, bağlantı bilgisi, hata metni) vermez. Sunucuya gelen diğer her istek varsayılan olarak reddedilir. Web sayfasının kendisi girişsiz açılır.
   - Girişsiz kullanıcı, var olmayan bir adres ile var olan ama erişim kuralı belirtilmemiş bir işlem için aynı ret yanıtını alır; hangi işlemlerin var olduğu yanıttan anlaşılmaz.
5. **Doğrulama.** `scripts/check` backend derlemesini, API testlerini, web tip denetimini, web testlerini, web derlemesini, gerçek PostgreSQL ile testi ve `docs/architecture.md` yasak bağımlılıklarını denetler. Bir adımın ihtiyacı karşılanmıyorsa adım atlanmaz, check kırmızı olur.
   - Yasak bağımlılıkların ilk dördü denetlenir. Beşincisi (kiracı bağlamı doğrulanmış üyelikten üretilir) giriş ve üyelik spec'inde denetlenir; bu spec'te kiracı yoktur.
6. **Yerelde çalıştırma.** Uygulamayı temiz bir kopyadan yerelde başlatma adımları `README.md`'dedir.

## User experience
- Flow: kullanıcı uygulamanın adresini açar → kontrol kendiliğinden başlar → sonucu görür → hata varsa "Tekrar dene"ye basar → kontrol yeniden başlar.
- States:

  | Durum | Metin | "Tekrar dene" |
  |---|---|---|
  | Yükleniyor | Kontrol ediliyor… | yok |
  | Çalışıyor | Sistem çalışıyor | yok |
  | Veritabanı hatası | Veritabanına ulaşılamıyor | var |
  | Sunucu hatası | Sunucuya ulaşılamıyor | var |

  Boş durum yok (sayfa liste veya kayıt göstermez). Yetkisiz durum yok (sayfa girişsiz açılır).
- Design reference: none — the flow above is the design
- Accessibility: sayfa dili Türkçe olarak tanımlıdır; "Tekrar dene" yalnız klavyeyle bulunur ve çalıştırılır, odak görünür; durum değişikliği ekran okuyucuya duyurulur; durum yalnız renkle anlatılmaz; metin kontrastı WCAG 2.2 AA düzeyindedir (normal metin en az 4,5:1).
- Ekran genişliği: sayfa 360 px ve üzeri genişliklerde yatay kaydırma olmadan kullanılır.

## Constraints & out of scope
- Sürümler `docs/conventions.md`'dedir; katmanlar ve sınırlar `docs/architecture.md`'dedir.
- Tam check hem geliştiricinin Windows makinesinde hem CI'da (Linux) çalışır. PostgreSQL'in iki ortamda nasıl sağlanacağı PLAN kapısında kararlaştırılır (`docs/testing.md`).
- Gizli bilgi repoya girmez (`docs/security.md`).
- Check adımları devreye girince eskiyen belgeler (`docs/testing.md` greenfield notu, `docs/conventions.md` "Enforced by tooling") güncellenir; `specs/backlog.md` B-1 kapanıyorsa kaydı silinir.
- Kapsam dışı: iş verisi ve iş kuralları (BR-1…BR-7), giriş, üyelik ve kiracı yönetimi, canlı ortama kurulum, HTTPS, yedekleme, girişsiz durum bilgisi için istek sınırlama (canlı ortam spec'inde ele alınır), otomatik yenileme, tarayıcı E2E testleri, B-2.

## Acceptance criteria
- [x] AC-1 — Temiz bir kopyada `README.md` adımlarıyla başlatılan uygulamada (web, sunucu ve veritabanı çalışırken) sayfa açıldığında kullanıcı başka bir işlem yapmadan "Sistem çalışıyor" görür; sonuç gerçek PostgreSQL'den alınan yanıta dayanır.
- [x] AC-2 — Kontrol sonuçlanana kadar "Kontrol ediliyor…" görünür; bu sırada hiçbir sonuç metni ve "Tekrar dene" görünmez.
- [x] AC-3 — Sunucu çalışır ama veritabanına ulaşılamazken veya veritabanı 3 saniye içinde yanıt vermezken kullanıcı en geç 5 saniyede "Veritabanına ulaşılamıyor" ve "Tekrar dene" görür.
- [x] AC-4 — Sunucuya bağlanılamadığında, sunucu 5 saniye içinde yanıt vermediğinde veya beklenmeyen ya da bozuk yanıt verdiğinde kullanıcı "Sunucuya ulaşılamıyor" ve "Tekrar dene" görür.
- [x] AC-5 — Hata giderildikten sonra "Tekrar dene"ye basılınca önce "Kontrol ediliyor…", sonra "Sistem çalışıyor" görünür; düğmeye basılmadan yeni kontrol başlamaz.
- [x] AC-6 — Girişsiz alınan durum yanıtı, sistem çalışırken ve veritabanına ulaşılamazken sürüm, sunucu adı, bağlantı bilgisi veya hata metni içermez.
- [x] AC-7 — Durum bilgisi dışında sunucuya gelen girişsiz istek reddedilir; erişim kuralı belirtilmeden eklenen yeni bir işlem de reddedilir ve ret yanıtı var olmayan bir adresinkiyle aynıdır.
- [x] AC-8 — Sayfa dört durumda da "Accessibility" maddelerinin tamamını karşılar ve 360 px genişlikte yatay kaydırma gerektirmez.
- [x] AC-9 — `./scripts/check` aynı commit için geliştiricinin Windows makinesinde ve CI'da `CHECK GREEN (full, …)` yazar; çalışan adımlar Requirement 5'teki denetimlerin tamamını kapsar.
- [x] AC-10 — Şunların her biri tek başına `./scripts/check`'i kırmızı yapar: backend derleme hatası, başarısız API testi, web tip hatası, başarısız web testi, web derleme hatası, denetlenen dört yasak bağımlılıktan herhangi birinin ihlali, PostgreSQL'in bulunmaması.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 (onaydan sonra içerik değişmedi) |
| Fix rounds | 2 |
| Review findings: real / noise / deferred | 2 / 1 / 1 (REVIEW 1/0/1, VERIFY 1/1/0) |
| Regressions introduced | 0 `main`'de; dalda 1 kez CI selftest kırmızı oldu, REVIEW'dan önce düzeltildi (plan A-2) |
| Bugs escaped to production | 0 (canlı ortam yok) |
