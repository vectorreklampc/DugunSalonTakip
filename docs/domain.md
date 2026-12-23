# Domain

## Ubiquitous language

| Term | Meaning | Notes / not to be confused with |
|---|---|---|
| İşletme / kiracı | Sistemde birbirinden yalıtılmış bir salon işletmesi hesabı | Kullanıcı değil; bir kullanıcı uygun yetkiyle işletmeye üye olabilir |
| Kullanıcı | Sisteme kendi e-postası ve parolasıyla giren kişi | İşletme değil; üyelik ve rol ayrı kavramlardır. E-postası tek yazımla tutulur |
| Sistem işletmecisi | Uygulamayı işleten kişi; hesap açar ve parola sıfırlar | İşletmenin yöneticisi değil; uygulama ekranında yeri yoktur, komut satırı aracını kullanır |
| Geçici parola | Sistem işletmecisinin verdiği ilk veya sıfırlanmış parola | Yalnız yeni parola belirlemeye ve çıkışa yarar |
| Oturum | Bir tarayıcıda girişten çıkışa kadar süren tanınma | Son işlemden 8 saat, girişten 7 gün sonra kendiliğinden biter |
| Salon / alan | Rezervasyon yapılabilen fiziksel mekân veya bölüm | Çakışma salon/alan ve zaman aralığı bağlamında değerlendirilir |
| Etkinlik türü | Rezervasyonun sınıfı | Düğün, nişan, kına, sünnet veya işletmenin tanımladığı tür |
| Opsiyon | Belirli süre için geçici tarih tutma | Süre işletme ayarıdır; süre dolunca otomatik iptal edilir ve alan serbest kalır |
| Kesin rezervasyon | Salon/alan ve zaman için onaylanmış kayıt | Aynı alan ve çakışan zamanlarda ikinci kesin rezervasyon olamaz |
| Ödeme kaydı | Rezervasyona bağlı tutar/tarih bazlı tahsilat veya iade hareketi | Kart numarası veya güvenlik verisi değildir |

## Business rules
1. **BR-1:** Her kayıt tek bir işletmeye aittir; kullanıcı yalnız yetkili olduğu işletmenin verisini görebilir/değiştirebilir.
2. **BR-2:** Rezervasyon durumu opsiyon, kesin rezervasyon, iptal veya tamamlandı değerlerinden biridir.
3. **BR-3:** Opsiyon süresi işletme ayarından belirlenir. Süre dolduğu anda opsiyon otomatik `İptal` durumuna geçer; iptal nedeni `opsiyon süresi doldu` olarak kaydedilir ve salon/alan yeniden müsait sayılır.
4. **BR-4:** Aynı salon/alan ve çakışan zaman aralığında iki kesin rezervasyon kabul edilmez; kontrol eşzamanlı isteklerde de sunucu tarafında atomik olarak korunur.
5. **BR-5:** Ödeme kaydı kesin ondalık tutar, para birimi ve tarihle tutulur; kart bilgisi alınmaz/saklanmaz.
6. **BR-6:** Etkinlik tarih/saatleri salonun yerel saat dilimine göre anlamlandırılır.
7. **BR-7:** Müşteri ve finans kayıtlarında değişiklik/silme denetim izi bırakır.

## Key domain invariants
Kiracı sınırı aşılmaz; çakışan kesin rezervasyon oluşmaz; finansal hareketler ve müşteri verisi sessizce değiştirilemez; kart verisi saklanmaz.

## Sensitive areas
- **Kiracı izolasyonu ve yetkilendirme:** işletmeler arası veri sızıntısı/erişim.
- **Kişisel veriler:** müşteri ve çalışan iletişim/üyelik kayıtları; yalnız gerekli veri.
- **Finans:** tahsilat/iade kayıtları ve değişiklik izi; ödeme aracı/kart verisi kapsam dışı.
- **Sözleşme ve iptal:** uygulama kayıt tutar; hukuki sonucu otomatik belirlemez.

Bu alanlara dokunan işler `Sensitive area: <name>` olarak işaretlenir ve ilgili insan kapıları uygulanır.
