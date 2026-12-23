# ADR 0002 — Veri erişimi Npgsql ve elle yazılmış SQL ile, şema numaralı SQL dosyalarıyla

- Status: Accepted
- Date: 2026-12-24

## Context
Spec 0003 ilk tabloları getirir. İşin çekirdeği atomik SQL'dir: hatalı deneme sayacı satır kilidiyle, oturum tek `UPDATE … RETURNING` ile, giriş ve sıfırlama yarışı `FOR SHARE` ile korunur. BR-4 (çakışan rezervasyon) da veritabanında atomik koruma isteyecektir. Npgsql projede zaten vardır.

## Decision
Infrastructure, PostgreSQL'e Npgsql ve elle yazılmış SQL ile erişir. Şema, `src/backend/Infrastructure/Schema/` altındaki numaralı SQL dosyalarıdır; Operator aracının `migrate` komutu bunları advisory lock altında, tek transaction'da uygular. Uygulanmış bir dosya değiştirilmez, değişiklik yeni dosyadır. API açılışta migration çalıştırmaz.

## Consequences
- Kilit, koşul ve transaction sınırı kodda açıkça görünür; yeni paket gerekmez.
- API, veritabanı kapalıyken de açılır (spec 0002) ve şema değiştirme işini üstlenmez.
- Sorgu ve satır eşlemesi elle yazılır; tablo sayısı arttıkça tekrar artar. SQL hatasını derleyici değil, PostgreSQL ile koşan testler yakalar.
- Her kurulum ve güncellemede `migrate` ayrıca çalıştırılmalıdır; unutulursa hesap uçları 500 verir.
- Geri alma dosyası yoktur; geri dönüş yeni bir ileri adımdır.

## Alternatives considered
- **EF Core ve migration'ları:** Eşlemeyi ve şema farkını üretir, ama yeni paketler getirir; buradaki kilitli komutlar yine elle SQL olurdu. Tablolar düz kaldığından sonradan eklenebilir.
- **Dapper:** Yalnız satır eşlemesini kısaltır; bugünkü birkaç sorgu, yeni bir paketi haklı çıkarmaz.
- **Ayrı migration aracı (Flyway, DbUp):** Olgundur, ama numaralı dosyaları sırayla uygulamak için ek bir bağımlılık veya çalışma ortamı ister.

## Revisit triggers
- Elle eşlemenin birden çok modülde aynı hatalara yol açması.
- Kesintisiz geçiş veya çok adımlı veri dönüşümü isteyen bir şema değişikliği.
