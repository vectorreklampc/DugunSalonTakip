# Spec 0003 — Kullanıcı hesabı, giriş ve oturum

- Status: In progress
- Mode: strict
- Plan: `specs/plans/0003-plan.md`
- Self-critique: done
- Sensitive area: Kiracı izolasyonu ve yetkilendirme; Kişisel veriler

## Intent
Salon işletmelerinin çalışanları sisteme kendi hesaplarıyla girmelidir; hangi işletmenin verisine kimin ulaşacağı ancak kullanıcı güvenle tanındıktan sonra belirlenebilir. Bu işten sonra sistem işletmecisi çalışana hesap açar, çalışan e-posta ve parolayla girer, ilk girişte kendi parolasını belirler ve işi bitince çıkar. Parola deneyen biri kısa sürede durdurulur ve hangi hesapların var olduğunu öğrenemez. İşletme, üyelik ve rol bu işte yoktur; BR-1 bu zeminin üzerine kurulan sonraki spec'te sağlanır.

## Requirements
1. **Hesap açma.** Kullanıcıyı yalnız sistem işletmecisi açar ve parolasını yalnız o sıfırlar. Herkese açık kayıt yoktur. Bu işlemler uygulama ekranında bulunmaz ve hiçbir kullanıcı bunları uygulama üzerinden yapamaz.
   - Kullanıcı hakkında yalnız e-posta ve ad soyad tutulur. Bir e-posta tek kullanıcıya aittir.
   - Hesap açma ve parola sıfırlama iz bırakır: ne zaman, hangi işlem, hangi kullanıcı. Parola ize yazılmaz.
2. **Giriş.** Kullanıcı e-posta ve parolayla girer. E-postada büyük/küçük harf ve baştaki/sondaki boşluk fark yaratmaz.
   - Bilinmeyen e-posta ile yanlış parola aynı yanıtı alır; yanıt hesabın var olup olmadığını belli etmez.
3. **Parola kuralı.** Parola 12–128 karakterdir. Harf, rakam veya simge zorunluluğu yoktur. Çok bilinen parolalar (örneğin `123456789012`, `qwerty123456`) reddedilir. Kural hem kullanıcının belirlediği hem sistem işletmecisinin verdiği parolaya uygulanır.
4. **Geçici parola.** Sistem işletmecisinin verdiği ilk veya sıfırlanmış parola geçicidir. Kullanıcı bu parolayla girince önce yeni parola belirler; belirlemeden çıkış dışında hiçbir işlem yapamaz. Yeni parola geçici parolayla aynı olamaz.
   - Kullanıcı yeni parola belirleyince o oturum sürer, kullanıcının diğer bütün oturumları biter.
   - Parola sıfırlanınca kullanıcının bütün oturumları biter ve varsa bekletmesi kalkar.
5. **Hatalı deneme.** Aynı e-postayla 15 dakika içinde 5 hatalı deneme yapılınca, beşinci denemeden başlayarak 15 dakika boyunca o e-postayla giriş kabul edilmez; doğru parola da reddedilir.
   - Kural kayıtlı olmayan e-postaya da aynı biçimde uygulanır. Bekletme sırasındaki denemeler süreyi uzatmaz.
   - Başarılı giriş sayacı sıfırlar. Bekletme, kullanıcının açık oturumunu kapatmaz.
6. **Oturum.** Oturum, son işlemden 8 saat sonra ve her durumda girişten 7 gün sonra biter. Kullanıcı istediği an çıkış yapar; çıkış yalnız o oturumu bitirir. Biten oturumla hiçbir işlem yapılamaz.
7. **Girişsiz erişim.** Girişsiz kullanıcıya yalnız giriş işlemi ve sistem durumu (spec 0002) açıktır. Diğer her istek varsayılan olarak reddedilir ve ret yanıtı var olmayan bir adresinkiyle aynıdır.
   - Uygulama adresi açılınca girişsiz kullanıcı giriş ekranını, oturumu açık kullanıcı ana ekranı görür.
   - Sistem durumu girişsiz açılan ayrı bir sayfadadır; giriş ekranından bağlantı verilir.
8. **Gizlilik.** Parola hiçbir yanıtta, iletide veya uygulama günlüğünde yer almaz. Uygulama günlüğü kullanıcının e-postasını ve adını içermez.

## User experience
- Flow: kullanıcı uygulama adresini açar → e-posta ve parolayı girer → parola geçiciyse yeni parolayı iki kez yazıp kaydeder → ana ekranda ad soyadını görür → "Çıkış yap"a basar → giriş ekranına döner.
- States:

  | Ekran | Durum | Kullanıcının gördüğü |
  |---|---|---|
  | Giriş | İlk açılış | E-posta, parola, "Giriş yap" ve "Sistem durumu" bağlantısı |
  | Giriş | Boş alan | Eksik alanın yanında "Bu alan zorunludur"; giriş denenmez |
  | Giriş | Gönderiliyor | "Giriş yapılıyor…"; ikinci gönderim yapılamaz |
  | Giriş | Hatalı bilgi | "E-posta veya parola hatalı" |
  | Giriş | Bekletme | "Çok fazla hatalı deneme. 15 dakika sonra yeniden deneyin." |
  | Giriş | Oturum bitti | "Oturumunuz sona erdi. Yeniden giriş yapın." |
  | Yeni parola | İlk açılış | Yeni parola, yeni parola tekrarı, "En az 12 karakter", "Kaydet" ve "Çıkış yap" |
  | Yeni parola | Boş alan | Eksik alanın yanında "Bu alan zorunludur" |
  | Yeni parola | Gönderiliyor | "Kaydediliyor…"; ikinci gönderim yapılamaz |
  | Yeni parola | Uzunluk | "Parola 12–128 karakter olmalı" |
  | Yeni parola | Çok bilinen | "Bu parola çok yaygın, başka bir parola seçin" |
  | Yeni parola | Geçiciyle aynı | "Yeni parola geçici paroladan farklı olmalı" |
  | Yeni parola | Tekrar uyuşmuyor | "Parolalar aynı değil" |
  | Ana ekran | Yükleniyor | "Yükleniyor…" |
  | Ana ekran | Açık | Ad soyad ve "Çıkış yap" |
  | Hepsi | Sunucu hatası | "Sunucuya ulaşılamıyor" ve "Tekrar dene"; girilen e-posta kaybolmaz |

  Sunucu 10 saniye içinde yanıt vermezse veya beklenmeyen yanıt verirse "Sunucu hatası" durumu görünür. Sistem durumu sayfasının durumları spec 0002'dekilerle aynıdır.
- Design reference: none — the flow above is the design
- Accessibility: sayfa dili Türkçe; her alanın görünür etiketi vardır; bütün akış yalnız klavyeyle tamamlanır ve odak görünür; hata iletisi ilgili alana bağlıdır ve ekran okuyucuya duyurulur; durum yalnız renkle anlatılmaz; metin kontrastı WCAG 2.2 AA (normal metin en az 4,5:1); parola yöneticisi ve yapıştırma engellenmez.
- Ekran genişliği: 360 px ve üzerinde yatay kaydırma gerekmez.

## Constraints & out of scope
- Sınırlar `docs/architecture.md` ve `docs/security.md`'dedir. `README.md`, yerelde ilk kullanıcının nasıl açılacağını anlatır.
- Spec 0002'ye göre iki değişiklik: giriş işlemi de girişsiz erişilebilir olur; sistem durumu sayfası uygulama adresinden ayrı bir sayfaya taşınır. Sistem durumunun içeriği ve davranışı değişmez.
- Hesap bekletme, e-postayı bilen birinin kullanıcıyı geçici olarak kilitlemesine izin verir; bu risk kabul edildi.
- Gerçek işletme verisiyle canlıya çıkmadan önce HTTPS ve self-servis parola sıfırlama gerekir; ikisi de ayrı spec'tir.
- Split: bu iş üç spec'e bölündü. Sıra: (1) bu spec; (2) işletme, üyelik, rol ve izolasyon (BR-1); (3) üyelerin ekrandan yönetimi.
- Spec (2) için kabul edilen kararlar, orada yeniden sorulmaz:
  - İşletmeyi ve üyeliği sistem işletmecisi açar; üyelik ve rol işlemleri iz bırakır.
  - Kullanıcı birden çok işletmeye üye olabilir, aynı anda tek işletmede çalışır. Tek üyelikte işletme doğrudan açılır, birden çoksa kullanıcı seçer.
  - Roller: Yönetici işletme adını görür ve değiştirir; Personel yalnız görür.
  - İşletme adı 1–100 karakterdir; iki işletme aynı adı taşıyabilir; eşzamanlı değişiklikte son kayıt geçerlidir.
  - Üyelik veya rol değişikliği bir sonraki işlemde geçerlidir. Başka işletmenin kaydı var olmayan kayıtla aynı yanıtı verir.
  - Bir sekmede işletme değişince eski işletmeyi gösteren sekmedeki işlem reddedilir ve veri değişmez.
  - Üyeliği olmayan kullanıcı girer, "Hesabınız bir işletmeye bağlı değil" iletisini ve yalnız "Çıkış yap"ı görür.
  - Spec 0002'nin ertelediği beşinci yasak bağımlılık (kiracı bağlamı doğrulanmış üyelikten üretilir) `scripts/check` ile orada denetlenir.
- Kapsam dışı: işletme, üyelik ve rol; geçici parola dışında isteğe bağlı parola değiştirme; geçici parolanın süresinin dolması; e-posta gönderimi; herkese açık kayıt; Google/Microsoft ile giriş; ikinci doğrulama adımı; IP bazlı istek sınırlama (canlı ortam spec'i); kullanıcı silme ve bilgilerini düzenleme.

## Acceptance criteria
- [ ] AC-1 — Kalıcı parolası olan kullanıcı doğru bilgilerle girince ana ekranda ad soyadını görür; e-postayı farklı büyük/küçük harfle veya kenar boşluğuyla yazmak sonucu değiştirmez.
- [ ] AC-2 — Kayıtlı olmayan e-posta ile yanlış parola sunucudan aynı yanıtı alır ve ekranda aynı iletiyi gösterir.
- [ ] AC-3 — 15 dakika içindeki 5. hatalı denemeden sonra doğru parola 15 dakika boyunca reddedilir, süre dolunca kabul edilir ve aradaki denemeler süreyi uzatmaz; 4 hatalı denemeden sonra doğru parola kabul edilir ve sayaç sıfırlanır; kayıtlı olmayan e-posta aynı yanıtları alır; açık oturum çalışmayı sürdürür.
- [ ] AC-4 — Son işlemden 8 saat sonra, sürekli kullanılsa da girişten 7 gün sonra ve çıkıştan sonra aynı oturumla yapılan istek reddedilir. Süresi biten kullanıcı giriş ekranında "Oturumunuz sona erdi" iletisini görür; bir oturumdan çıkış, kullanıcının diğer oturumunu bitirmez.
- [ ] AC-5 — Geçici parolayla giren kullanıcının çıkış ve yeni parola belirleme dışındaki istekleri, sunucuya doğrudan gönderilse de reddedilir. 11 ve 129 karakterlik, çok bilinen ve geçiciyle aynı parola reddedilir; 12 ve 128 karakterlik parola kabul edilir. Sonrasında yalnız yeni parolayla girilir ve kullanıcının diğer oturumları biter.
- [ ] AC-6 — Sistem işletmecisi parolayı sıfırlayınca kullanıcının açık oturumlarının bir sonraki isteği reddedilir, eski parola geçmez, bekletme kalkar ve verilen parola geçici sayılır.
- [ ] AC-7 — Sistem işletmecisinin açtığı kullanıcı verilen parolayla girebilir; aynı e-postanın farklı yazımıyla ikinci kullanıcı açılamaz ve kural dışı parola kabul edilmez. Hesap açma ve parola sıfırlama zamanı, işlemi ve kullanıcıyı içeren bir iz bırakır; izde parola yoktur.
- [ ] AC-8 — Giriş ve sistem durumu dışındaki her girişsiz istek var olmayan bir adresinkiyle aynı ret yanıtını alır; hesap açma ve başkasının parolasını sıfırlama, girişli kullanıcı için de uygulama üzerinden mümkün değildir. Uygulama adresi girişsiz kullanıcıya giriş ekranını açar; sistem durumu sayfası buradan girişsiz açılır ve spec 0002'deki gibi çalışır.
- [ ] AC-9 — Başarılı ve hatalı giriş, bekletme, yeni parola belirleme, parola sıfırlama ve sunucu hatası sırasında parola hiçbir yanıtta ve uygulama günlüğünde, e-posta ve ad soyad uygulama günlüğünde yer almaz.
- [ ] AC-10 — "States" tablosundaki her durum belirtilen metinle görünür; ekranlar bu durumlarda "Accessibility" maddelerini karşılar ve 360 px genişlikte yatay kaydırma gerektirmez.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
