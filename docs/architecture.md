# Architecture

## System overview
Bu çok kiracılı uygulama, düğün salonlarının rezervasyon, etkinlik ve ödeme kayıtlarını yönetir. .NET 10 LTS ve PostgreSQL 18 üzerinde API-first, katmanlı bir modüler monolit olarak kurulur; aynı API web istemcisini ve ilerideki masaüstü/mobil istemcileri destekler. Tek dağıtım birimi başlangıçta operasyonu sade tutar; katman sınırları istemci ve veri erişimini ayırır.

## Modules / components and ownership
| Module | Single responsibility | Owns |
|---|---|---|
| API | HTTP sözleşmeleri, kimlik doğrulama ve istek sınırı | Kaynak sahipliği yok |
| Operator | Sistem işletmecisinin komut satırı aracı: şema, hesap açma, parola sıfırlama | Kaynak sahipliği yok |
| Application | Kullanım senaryoları ve katmanlar arası orkestrasyon | Kaynak sahipliği yok |
| Domain | İş kuralları ve invariants | İşletme, rezervasyon ve ödeme kavramları |
| Accounts | Kullanıcı hesabı, giriş, oturum ve hatalı deneme sınırı | Kullanıcı, oturum ve hesap izi |
| Tenancy & access | İşletme üyeliği ve yetki bağlamı | İşletme ve üyelik kavramları |
| Booking & events | Salon/alan takvimi, etkinlik türü ve rezervasyon akışı | Talep ve rezervasyon kavramları |
| Finance | Rezervasyona bağlı tahsilat kayıtları | Ödeme hareketleri |
| Infrastructure | Kalıcılık ve dış sistem uyarlamaları | Domain sahipliği yok |
| Web client | Türkçe arayüz; API tüketimi | İş verisi sahipliği yok |

## Communication rules
API ve Operator → Application → Domain yönünde çağrı yapılır; Application, Domain'i orkestre eder. Infrastructure, iç katmanların tanımladığı arayüzleri uygular; API'nin ve Operator'ın ayrı composition root'larında bağlanır. Hesap yönetimi kullanım senaryolarını yalnız Operator bağlar, API onlara başvurmaz. Web istemcisi yalnız HTTP API ile konuşur. Domain, Infrastructure veya istemci ayrıntılarına bağımlı olmaz. Başlangıçta servisler arası mesajlaşma veya ayrı dağıtımlar yoktur.

Oturumun ve veri erişiminin gerekçeleri: [ADR 0001](decisions/0001-server-side-sessions.md), [ADR 0002](decisions/0002-npgsql-and-numbered-sql.md).

## Forbidden dependencies (make them testable)
- Domain, ASP.NET Core, PostgreSQL ve Infrastructure paketlerine başvuramaz.
- Application, API veya Web client katmanına başvuramaz.
- API ve Operator, veri erişimini doğrudan yapamaz; Application kullanım senaryolarını çağırır.
- Web client, veritabanına veya sunucu katmanlarına doğrudan bağlanamaz; yalnız API sözleşmesini kullanır.
- Kiracı bağlamı istemcinin serbestçe gönderdiği kimlikten yetkilendirilemez; API doğrulanmış üyelikten üretir.

## Deliberately out of scope
Müşteri portalı, masaüstü ve mobil uygulamalar, sanal POS/kart verisi, e-fatura ve muhasebe, stok/depo, ayrı mikroservisler.
