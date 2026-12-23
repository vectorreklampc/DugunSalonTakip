# DugunSalonTakip

Built with ANEW v2.3.2 — the rules are in AGENTS.md.

Düğün salonlarının rezervasyon, etkinlik ve ödeme takibi için web uygulaması. Şu an kullanıcı girişi ve sistem durumu sayfası vardır; işletme, rezervasyon ve ödeme kayıtları henüz yoktur.

## Yerelde çalıştırma

Gerekenler: .NET SDK 10.0.303 veya üstü (10.0 serisi), Node.js 24 veya üstü, çalışan Docker. Boş olması gereken portlar: 15432, 5080, 5173.

Komutlar depo kökünde çalıştırılır.

1. Veritabanını başlatın:

   ```sh
   docker compose up --detach --wait
   ```

2. Veritabanı şemasını kurun. Depoyu her güncellediğinizde de çalıştırın; şema güncelse bir şey değiştirmez:

   ```sh
   dotnet run --project src/backend/Operator -- migrate
   ```

3. İlk kullanıcıyı açın. Komut geçici bir parola sorar (12–128 karakter); yazdığınız parola ekranda görünmez. Bu komutu PowerShell veya cmd penceresinde çalıştırın: Git Bash penceresi, ayarına göre parolayı gösterebilir.

   ```sh
   dotnet run --project src/backend/Operator -- create-user --email ayse@example.com --name "Ayşe Yılmaz"
   ```

4. Sunucuyu başlatın; bu terminal açık kalır:

   ```sh
   dotnet run --project src/backend/Api
   ```

5. İkinci bir terminalde web arayüzünü başlatın; `npm ci` yalnız ilk seferde ve paketler değişince gerekir:

   ```sh
   npm ci --prefix src/web
   npm --prefix src/web run dev
   ```

6. Tarayıcıda <http://127.0.0.1:5173> adresini açın, açtığınız kullanıcıyla girin ve yeni parolanızı belirleyin. Ana ekranda ad soyad görünür. Sistem durumu girişsiz açılır: <http://127.0.0.1:5173/sistem-durumu>.

Durdurmak için iki terminalde `Ctrl+C`, ardından `docker compose down`. Veritabanındaki veriler korunur; onları da silmek için `docker compose down --volumes`.

## Sistem işletmecisinin işlemleri

Hesap açma ve parola sıfırlama uygulama ekranında yoktur; yalnız bu komut satırı aracıyla yapılır.

```sh
dotnet run --project src/backend/Operator -- create-user --email <e-posta> --name "<ad soyad>"
dotnet run --project src/backend/Operator -- reset-password --email <e-posta>
```

- Verilen parola geçicidir; kullanıcı ilk girişte kendi parolasını belirler.
- Sıfırlama, kullanıcının bütün oturumlarını bitirir ve hatalı deneme bekletmesini kaldırır.
- Araç, veritabanını `ConnectionStrings__Database` ortam değişkeninden okur. `dotnet run` yereldeki değeri kendisi verir.
- Her işlem iz bırakır (zaman, işlem, kullanıcı). İzi okumak için:

  ```sh
  docker compose exec database psql -U postgres -d dugunsalontakip -c "SELECT happened_at, operation, email FROM audit_entry JOIN app_user ON app_user.id = user_id ORDER BY audit_entry.id"
  ```

## Doğrulama

`npm ci --prefix src/web` bir kez çalıştırılmış ve Docker açık olmalıdır.

```sh
./scripts/check          # tam denetim
./scripts/check --fast   # hızlı denetim, Docker istemez
```
