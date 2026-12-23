# ADR 0001 — Oturum sunucuda tutulur

- Status: Accepted
- Date: 2026-12-24

## Context
Spec 0003 kullanıcı girişini getirir. Çıkış ve parola sıfırlama, açık bir oturumu bir sonraki istekte bitirmek zorundadır; oturum ayrıca son işlemden 8 saat, girişten 7 gün sonra biter. İlk istemci tarayıcıdır, ileride masaüstü ve mobil istemciler gelebilir. Tek dağıtım birimi ve tek veritabanı vardır.

## Decision
Oturumu PostgreSQL'deki `user_session` satırı belirler. Tarayıcı yalnız rastgele 32 baytlık bir token taşır (`HttpOnly`, `SameSite=Strict`, Development dışında `Secure` çerez); veritabanı token'ın yalnız SHA-256 özetini tutar. Her istek, satırı tek bir SQL komutuyla hem denetler hem uzatır.

## Consequences
- Çıkış, parola belirleme ve sıfırlama anında etkilidir; satırı silmek yeter.
- Veritabanını okuyan biri açık bir oturumu devralamaz; sayfadaki bir betik token'ı okuyamaz.
- Kimlik isteyen her istek veritabanına bir yazma yapar ve veritabanı kapalıyken çalışmaz. Sistem durumu ucu bu yüzden kimlik sorgusu yapmaz.
- `Secure` çerez, HTTPS'siz bir canlı kurulumda girişi olanaksız kılar; bu isteyerek böyledir.
- ASP.NET Core'un hazır çerez kimlik doğrulaması kullanılmaz; onun getirdiği Data Protection anahtarlarının saklanması gerekmez.

## Alternatives considered
- **JWT:** Sunucuda durum tutmaz, ama süresi dolmadan geri alınamaz. Geri almak için tutulacak kara liste, aynı veritabanı sorgusunu geri getirir.
- **ASP.NET Core Identity ve çerezi:** Hazırdır, ama EF Core'u, bu işte istenmeyen tabloları ve anahtar saklamayı getirir. Oturumu anında bitirmek yine her istekte bir sorgu ister.

## Revisit triggers
- Çerez taşıyamayan bir istemci (masaüstü, mobil) veya ikinci bir dağıtım birimi.
- Oturum yazmalarının ölçülen yükte darboğaz olması.
- Google/Microsoft ile giriş veya ikinci doğrulama adımı.
