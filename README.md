# DugunSalonTakip

Built with ANEW v2.3.2 — the rules are in AGENTS.md.

Düğün salonlarının rezervasyon, etkinlik ve ödeme takibi için web uygulaması. Şu an yalnız sistem durumu sayfası vardır.

## Yerelde çalıştırma

Gerekenler: .NET SDK 10.0.303 veya üstü (10.0 serisi), Node.js 24 veya üstü, çalışan Docker. Boş olması gereken portlar: 15432, 5080, 5173.

Komutlar depo kökünde çalıştırılır.

1. Veritabanını başlatın:

   ```sh
   docker compose up --detach --wait
   ```

2. Sunucuyu başlatın; bu terminal açık kalır:

   ```sh
   dotnet run --project src/backend/Api
   ```

3. İkinci bir terminalde web arayüzünü başlatın; `npm ci` yalnız ilk seferde ve paketler değişince gerekir:

   ```sh
   npm ci --prefix src/web
   npm --prefix src/web run dev
   ```

4. Tarayıcıda <http://127.0.0.1:5173> adresini açın. Sayfada "Sistem çalışıyor" yazar.

Durdurmak için iki terminalde `Ctrl+C`, ardından `docker compose down`. Veritabanındaki veriler korunur; onları da silmek için `docker compose down --volumes`.

## Doğrulama

`npm ci --prefix src/web` bir kez çalıştırılmış ve Docker açık olmalıdır.

```sh
./scripts/check          # tam denetim
./scripts/check --fast   # hızlı denetim, Docker istemez
```
