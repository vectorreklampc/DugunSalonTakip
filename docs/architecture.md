# Architecture

## System overview
Bu çok kiracılı uygulama, düğün salonlarının rezervasyon, etkinlik ve ödeme kayıtlarını yönetir. .NET 10 LTS ve PostgreSQL 18 üzerinde API-first, katmanlı bir modüler monolit olarak kurulur; aynı API web istemcisini ve ilerideki masaüstü/mobil istemcileri destekler. Tek dağıtım birimi başlangıçta operasyonu sade tutar; katman sınırları istemci ve veri erişimini ayırır.

## Modules / components and ownership
| Module | Single responsibility | Owns |
|---|---|---|
| API | HTTP sözleşmeleri, kimlik doğrulama ve istek sınırı | Kaynak sahipliği yok |
| Application | Kullanım senaryoları ve katmanlar arası orkestrasyon | Kaynak sahipliği yok |
| Domain | İş kuralları ve invariants | İşletme, rezervasyon ve ödeme kavramları |
| Tenancy & access | İşletme üyeliği ve yetki bağlamı | İşletme ve üyelik kavramları |
| Booking & events | Salon/alan takvimi, etkinlik türü ve rezervasyon akışı | Talep ve rezervasyon kavramları |
| Finance | Rezervasyona bağlı tahsilat kayıtları | Ödeme hareketleri |
| Infrastructure | Kalıcılık ve dış sistem uyarlamaları | Domain sahipliği yok |
| Web client | Türkçe arayüz; API tüketimi | İş verisi sahipliği yok |

## Communication rules
API → Application → Domain yönünde çağrı yapılır; Application, Domain'i orkestre eder. Infrastructure, iç katmanların tanımladığı arayüzleri uygular ve API'nin composition root'unda bağlanır. Web istemcisi yalnız HTTP API ile konuşur. Domain, Infrastructure veya istemci ayrıntılarına bağımlı olmaz. Başlangıçta servisler arası mesajlaşma veya ayrı dağıtımlar yoktur.

## Forbidden dependencies (make them testable)
- Domain, ASP.NET Core, PostgreSQL ve Infrastructure paketlerine başvuramaz.
- Application, API veya Web client katmanına başvuramaz.
- API, veri erişimini doğrudan yapamaz; Application kullanım senaryolarını çağırır.
- Web client, veritabanına veya sunucu katmanlarına doğrudan bağlanamaz; yalnız API sözleşmesini kullanır.
- Kiracı bağlamı istemcinin serbestçe gönderdiği kimlikten yetkilendirilemez; API doğrulanmış üyelikten üretir.

## Deliberately out of scope
Müşteri portalı, masaüstü ve mobil uygulamalar, sanal POS/kart verisi, e-fatura ve muhasebe, stok/depo, ayrı mikroservisler.
