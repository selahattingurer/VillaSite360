# VillaSite360

**Site yönetimi ERP / SaaS platformu** — 251 villalık yerleşke için uçtan uca yönetim paneli, malik/kiracı portalı ve finansal çekirdek.

> Sürüm: 1.0 · Teknoloji: ASP.NET Core 10 + EF Core · React 19 + TypeScript + Ant Design · SQLite (dev) / SQL Server (prod)

---

## 1. Ne içeriyor?

| Modül | Kapsam |
|---|---|
| **Kimlik ve yetki** | JWT access token + rotasyonlu refresh token, BCrypt parola, 7 rol, izin (PermissionCode) bazlı API yetkilendirme, site/villa kapsam kontrolü, login log, hesap kilitleme |
| **Site genel görünüm** | Kuş bakışı yerleşim planı: 7 şerli sıra evler, tıklanabilir evler (numara + malik + bakiye), numara/malik arama, sürükle-bırak sıra düzeni, şematik + uydu görünümü, villa numarası eşleştirme |
| **Kullanıcı / rol / yetki** | Kullanıcı oluşturma-düzenleme, parola sıfırlama, site bazlı rol atama; rol kartlarında üyeler, gruplanmış yetki editörü, özel rol oluşturma/silme; menü ve paneller izinlere göre filtrelenir |
| **Çoklu site / marka** | Site bazlı logo, kapak görseli, ana/vurgu rengi, slogan, giriş başlığı/açıklaması, destek bilgileri; girişte site seçici, `?site=CODE` ve alt alan adı desteği; e-posta site bazında benzersiz |
| **Günün nabzı** | TCMB döviz kurları, Open-Meteo 5 günlük hava durumu (site koordinatına göre), RSS güncel haberler; bellek içi cache ve hata durumunda örnek veri |
| **Site / villa** | Site, blok, villa, 251 villa seed, villa kartı + sekmeler (genel, malikler, kiracılar, cari ekstre, borçlar, araçlar), filtre/sayfalama/sıralama |
| **Sakinler** | Malik ve kiracı kartları, hisse oranı (%100 kontrolü), tarih aralıklı sahiplik, kira dönemleri, araçlar, KVKK onay takibi |
| **Cari hesap** | Villa / malik / kiracı carileri, tek defter (Account + AccountTransaction), açılış-kapanış bakiyeli ekstre, manuel borç/alacak hareketi |
| **Aidat ve borç** | Aidat tanımları (tüm villalar / blok / seçili villalar), önizlemeli toplu üretim, mükerrer kontrolü, gecikme faizi (parametrik oran + grace), manuel borç |
| **Tahsilat** | Makbuz numaralı tahsilat, **FIFO** otomatik dağıtım + manuel dağıtım, kısmi ödeme, avans, **iptal = ters kayıt**, idempotency anahtarı |
| **Finans** | Gelir, gider, kasa, banka, virman, kategoriler, hesaplanan bakiye, bütçe |
| **Personel** | Personel kartı, departman/pozisyon, izin talebi/onayı, avans talebi/onayı, aylık bordro özeti |
| **Demirbaş / bakım** | Demirbaş kartı, zimmet, periyodik bakım planı, geciken/yaklaşan bakım uyarıları, bakım geçmişi |
| **Talep / arıza** | Talep açma, personel atama, durum akışı (Open → Assigned → InProgress → Completed/Cancelled), işlem geçmişi, memnuniyet puanı; dashboard'da tüm durumların adet bazlı özeti (İptal dahil) |
| **Duyuru** | Hedef kitle (tüm site/blok/villa/malik/kiracı), sabitleme, yayın/geçerlilik tarihi, okundu takibi |
| **Doküman** | Klasör + dosya yükleme/indirme, villa ilişkisi, 25 MB / tür doğrulaması, yerel depolama (S3/Azure'a taşınabilir arayüz) |
| **Raporlar** | Borçlu villalar (Excel export), tahsilat raporu, gelir-gider, bütçe karşılaştırma, dashboard KPI + grafikler |
| **Portal** | Malik/kiracı için kendi villası, borçları, ekstresi, duyuruları ve talepleri; site geneli veriye erişim yok |

## 2. Hızlı Başlangıç

### Gereksinimler
- .NET SDK **10.0** (veya 9.0 — `TargetFramework` değiştirilebilir)
- Node.js **20+** ve npm
- (Opsiyonel) SQL Server 2022+

### 1) API
```bash
cd src/VillaSite360.Api
dotnet run --urls http://localhost:5080
```
İlk çalıştırmada `villasite360.db` (SQLite) oluşturulur ve **idempotent seed** çalışır:
251 villa, 2.259+ borç, ~1.500 tahsilat, personel, demirbaş, talepler, duyurular ve kullanıcılar.

- Swagger: http://localhost:5080/swagger
- Health: http://localhost:5080/health/live · `/health/ready`

### 2) Web
```bash
cd web
npm install
npm run dev
```
Arayüz: **http://localhost:5173** (Vite, `/api` isteklerini 5080'e proxy'ler)

### 3) Windows kısayolları
```bat
scripts\start-api.cmd     :: API'yi ayrı pencerede başlatır
scripts\start-web.cmd     :: Vite'ı ayrı pencerede başlatır
scripts\start-all.cmd     :: ikisini birlikte
scripts\reset-db.cmd      :: veritabanı + yüklenen dosyaları sıfırlar (yeniden seed)
```

## 3. Demo Hesaplar

| Rol | E-posta | Parola | Not |
|---|---|---|---|
| SuperAdmin | `admin@villasite360.com` | `Admin123!` | Tüm modüller |
| SitePresident | `baskan@villasite360.com` | `Baskan123!` | Gözetim + onaylar |
| SiteManager | `yonetici@villasite360.com` | `Yonetici123!` | Günlük operasyon |
| Accounting | `muhasebe@villasite360.com` | `Muhasebe123!` | Cari, aidat, tahsilat, finans |
| Security | `guvenlik@villasite360.com` | `Guvenlik123!` | Talep/güvenlik |
| Owner (portal) | `malik@villasite360.com` | `Malik123!` | A001 villası, sadece kendi verisi |
| Tenant (portal) | `kiraci@villasite360.com` | `Kiraci123!` | Kiraladığı villa kapsamı |
| SiteManager (MARMARA) | `marmara@villasite360.com` | `Marmara123!` | Marmara Villaları (Bursa) |

> Portal kullanıcıları `/portal` adresine yönlenir; başka bir villanın ekstresini açmaya çalıştığında API **403** döner (UAT-09).

## 4. Mimari

```
VillaSite360.slnx
├─ src/
│  ├─ VillaSite360.Domain/          Entity, enum, iş kuralları (bağımsız)
│  ├─ VillaSite360.Application/     DTO, servisler, yetki kataloğu, transaction akışları
│  │   └─ Features/{Villas,Residents,Accounts,Dues,Collections,Finance,Hr,Assets,Tickets,Communications,Dashboard,Reports,Documents,Settings,Auth}
│  ├─ VillaSite360.Infrastructure/  EF Core DbContext, seed, JWT, BCrypt, dosya depolama
│  └─ VillaSite360.Api/             Controllers, auth policy, ProblemDetails middleware, Swagger
├─ web/                             React 19 + TS + Vite + Ant Design + TanStack Query + Recharts
├─ scripts/                         Windows başlatma / sıfırlama
├─ deploy/                          Docker + Nginx örnekleri
└─ docs/                            Mimari ve iş kuralları notları
```

**Bağımlılık yönü:** Api → Infrastructure → Application → Domain. CQRS/MediatR yerine dokümandaki "aşırı katmanlaşma yaratma" notuna uygun, feature bazlı servis katmanı kullanıldı.

### Veritabanı
- Dev: `Database:Provider = "Sqlite"` (kurulum gerektirmez).
- Prod: `appsettings.json` içinde
  ```json
  "Database": { "Provider": "SqlServer" },
  "ConnectionStrings": { "Default": "Server=...;Database=VillaSite360;User Id=...;Password=...;" }
  ```
  `EnsureCreated` ile şema oluşur; EF migration kullanmak isterseniz `Microsoft.EntityFrameworkCore.Design` hazır, `dotnet ef migrations add InitialCreate` ile geçebilirsiniz.
- Para alanları: SQL Server'da `decimal(18,2)`; SQLite'ta doğru sıralama için `double` dönüşümü.
- Tüm iş tablolarında `SiteId` (çoklu site hazır), `IsDeleted` (soft delete), `CreatedDate/CreatedUserId/UpdatedDate/UpdatedUserId`.
- Hassas alanlar audit payload'ına yazılmaz (`PasswordHash`, `IdentityNumber` maskelenir).

## 5. Kritik İş Kuralları (uygulanmış)

1. **Aidat üretimi**: kapsam → aktif villalar → önizleme → `Site + Villa + DueDefinition + Period` bazında mükerrer atlama → tek transaction → başarı/atlanan/hata raporu. (`POST /due-definitions/{id}/preview` ve `/generate`)
2. **Cari defter**: Borç = Debit, Alacak = Credit. Bakiye = açılış + Σdebit − Σcredit. Ekstrede açılış, hareketler, kapanış tutarlıdır.
3. **Tahsilat**: tutar > 0; manuel dağıtım (opsiyonel) + kalan **FIFO**; fazla ödeme avans olarak kalır; makbuz no üretilir; `Idempotency-Key` ile tekrar engellenir.
4. **Tahsilat iptali**: orijinal kayıt silinmez; `IADE` türünde ters kayıt oluşur, dağıtımlar geri alınır, borç durumları yeniden hesaplanır, gerekçe + kullanıcı saklanır.
5. **Gecikme faizi**: `InterestParameter` (aylık oran, grace gün, basit/bileşik) üzerinden günlük hesaplanır, fark kadar `FAIZ` hareketi yazılır; tekrar çalıştırma mükerrer üretmez.
6. **Hisse kontrolü**: aktif `VillaOwner` hisse toplamı %100'ü aşamaz; ilişki bitişi tarihsel kaydı korur.
7. **Soft delete**: villa silme = pasife alma; açık borcu olan villa pasife alınamaz.
8. **Yetki**: her endpoint `[HasPermission("...")]` ile korunur; portal kullanıcısı yalnızca `villaId` kapsamındaki veriyi görür.
9. **Audit**: `SaveChanges` sırasında ekleme/güncelleme/silme kayıtları `AuditLog`'a eski/yeni JSON olarak yazılır.

## 6. Önemli API Uçları (özet)

Kök: `/api/v1` · Kimlik: `Authorization: Bearer {token}` · Hatalar: RFC 9457 ProblemDetails

| Grup | Uçlar |
|---|---|
| Auth | `POST /auth/login`, `/auth/refresh`, `/auth/logout`, `GET /auth/me` |
| Dashboard | `GET /dashboard/summary` |
| Villa | `GET/POST /villas`, `GET/PUT/DELETE /villas/{id}`, `/villas/{id}/accounts`, `/statement`, `/dues`, `/owners`, `/tenants`, `/villas/lookup`, `/villas/blocks` |
| Public marka | `GET /public/sites`, `GET /public/site-branding?code=`, `GET /public/site-branding/{siteId}/logo|hero` |
| Marka ayarları | `GET/PUT /settings/branding`, `POST /settings/branding/{kind}/upload`, `DELETE /settings/branding/{kind}` |
| Entegrasyon | `GET /integrations/dashboard-pulse` (döviz + hava + haber, `force=true` ile cache atlanır) |
| Site planı | `GET /site-map`, `POST/PUT/DELETE /site-map/rows`, `PUT /site-map/rows/{id}/position`, `POST /site-map/rows/{id}/swap`, `POST /site-map/units/{id}/assign`, `/unassign`, `POST /site-map/generate`, `POST/PUT/DELETE /site-map/objects`, `PUT /site-map/objects/{id}/position`, `PUT /site-map/plan` |
| Sakinler | `GET/POST /owners`, `/owners/{id}`, `GET/POST /tenants`, `/tenants/{id}` |
| Cari | `GET /accounts/{id}/statement`, `POST /accounts/transactions`, `GET /accounts/transaction-types` |
| Aidat | `GET/POST /due-definitions`, `PUT/DELETE /due-definitions/{id}`, `GET .../preview`, `POST .../generate`, `GET/POST /dues`, `POST /dues/apply-interest` |
| Tahsilat | `GET/POST /collections`, `GET /collections/{id}`, `POST /collections/{id}/cancel` |
| Finans | `GET/POST /incomes`, `/expenses`, `GET /cash-accounts`, `/bank-accounts`, `POST /transfers` |
| İK | `GET/POST /employees`, `/leave-requests`, `/advance-requests`, `GET /payroll-summary` |
| Demirbaş | `GET/POST /assets`, `/assets/maintenance-plans`, `/assets/maintenance-records` |
| Talep | `GET/POST /tickets`, `POST /tickets/{id}/assign`, `/status`, `/rate`, `GET /tickets/stats` |
| Duyuru | `GET/POST /announcements`, `GET /announcements/portal`, `POST /announcements/{id}/read` |
| Rapor | `GET /reports/debtors` (+`/export`), `/collections`, `/income-expense`, `/budget-comparison` |
| Doküman | `GET/POST /documents`, `POST /documents/folders`, `GET /documents/{id}/download` |
| Ayar | `GET/PUT /settings/site`, `/settings/blocks`, `GET /settings/users`, `GET /settings/permissions`, `POST/PUT/DELETE /settings/roles`, `POST /settings/roles/{id}/users` |

Tam şema: **Swagger UI** (`/swagger`).

## 7. Güvenlik Notları

- JWT access token 120 dk, refresh token 7 gün, **rotasyonlu** ve SHA-256 hash'li saklanır; iptal edilebilir.
- Parola: BCrypt (work factor 11). 5 hatalı denemede 15 dk kilit, `LoginLog` kaydı.
- Site/villa kapsamı her sorguda zorunlu; SuperAdmin tüm siteye erişebilir.
- CORS: yalnızca yapılandırılmış origin'ler. Güvenlik başlıkları middleware ile eklenir.
- Dosya yükleme: uzantı beyaz listesi + 25 MB limit + depo dışına yol çıkışı engeli.
- Üretimde: `Jwt:Key`, connection string ve admin parolası secret manager / environment üzerinden verilmeli, HTTPS zorunlu olmalı.

## 8. Seed Verisi

- 1 site (`VillaSite360 Park Evleri`), 3 blok (A/B/C), **251 villa**
- 285 malik (34 villada 50/50 hisse), 181 aktif kiracı, araçlar
- 8 aylık aidat + ek aidat, ~1.500 tahsilat (FIFO dağıtımlı), gecikmiş borçlar ve faizler
- 14 personel, izin/avans talepleri, 15 demirbaş + bakım planları, 12 talep, 6 duyuru
- 8 aylık gelir-gider, bütçe, kasa/banka açılışları, bildirim şablonları
- **38 bina / 251 yuva** parametrik yerleşim planı, 6 varsayılan ortak alan (havuz, market, sosyal tesis, çocuk parkı, otopark, güvenlik)
- Site koordinatları (`41.1212, 29.0951`) — hava durumu bu konuma göre alınır
- İkinci demo site **MARMARA** (Bursa) ve site bazlı marka kayıtları

Seed idempotenttir: veritabanı doluysa tekrar oluşturmaz. Sıfırlamak için `scripts\reset-db.cmd`.

## 9. Site Genel Görünüm (Parametrik Yerleşim Planı)

- **Parametrik kurulum**: blok sayısı, her blok için bina sayısı, bina başına ev sayısı ve yerleşim kolon sayısı girilir. Son bina, bloktaki villa sayısına göre otomatik kısalır (ör. 100 villa → 14×7 + 1×2).
- **Ortak alanlar**: havuz, market, sosyal tesis, çocuk parkı, otopark, güvenlik kulübesi, spor alanı, hobi bahçesi ve özel ortak alan. Ekleme, düzenleme, silme; plan üzerinde **sürükle-bırak** ve **boyutlandırma**.
- **Şematik plan**: yollar, site sınırı, giriş, yeşil alan; ortak alanlar ayrı nesneler olarak gösterilir.
- **Uydu görünümü**: `web/public/site-plan.png` arka planı üzerine binalar ve ortak alanlar bindirilir; sürükleyerek gerçek konumlara hizalanabilir.
- **Etkileşim**: eve tıkla → numara, blok, malik, kiracı, açık borç, cari bakiye; "Villa Kartını Aç", "Tahsilat Al", "Malik/Kiracı Bilgileri".
- **Arama**: villa no veya malik adı; seçimde ilgili eve otomatik kaydırma.
- **Numara eşleştirme**: boş yuvaya tıkla → villa seç + planda görünecek numarayı yaz. Numara değişirse `Villa.VillaNo` ve ana cari hesap kodu güncellenir.
- **Bina düzenleme**: bina/sıra taşıma (sürükle), dönüş, yuva sayısı, ev ölçüsü, silme, yeni bina.
- Renk kodu: kırmızı = 3.000 TL üzeri borç, sarı = az borç, yeşil = borç yok, desenli = boş yuva.
- **Tesis paleti**: futbol, basketbol, tenis, voleybol sahası; yürüyüş parkuru, süs havuzu, kafe, amfi tiyatro, barbekü, bisiklet parkı, köpek parkı, geri dönüşüm ve özel alanlar. Paletten haritaya **sürükle-bırak** veya karta tıklayarak ekleme.
- **Bina yer değiştirme**: bir binayı diğer binanın üzerine bırakınca iki bina konum/dönüş olarak yer değiştirir (hedef bina turuncu çerçeve ile vurgulanır).
- **Tasarım yardımcıları**: 20 px ızgara, ızgaraya yapıştırma (snap), nesne döndürme tutamacı, sağ alttan boyutlandırma, ortak alan kopyalama.
- **API**: `POST /site-map/generate` (parametrik üretim), `POST /site-map/rows/{id}/swap` (bina yer değiştirme), `POST/PUT/DELETE /site-map/objects` (ortak alanlar), `PUT /site-map/objects/{id}/position` (taşıma/boyutlandırma/döndürme).

## 10. Dış Veri Entegrasyonları

Dashboard üzerindeki **Günün Nabzı** alanı üç anahtarsız (API key gerektirmeyen) servisi kullanır:

| Veri | Kaynak | Not |
|---|---|---|
| Döviz kurları | **TCMB** `today.xml` | USD / EUR / GBP alış-satış, bülten tarihi |
| Hava durumu | **Open-Meteo** forecast + geocoding | Anlık + 5 günlük; site enlem/boylamı yoksa il/ilçe ile geocode |
| Haberler | **NTV Ekonomi, NTV Türkiye, BBC Türkçe** RSS/Atom | Başlık, kaynak, yayın zamanı, bağlantı |

- Backend `ExternalDataService` üzerinden çağrılır; tarayıcıya API anahtarı sızmaz.
- Yanıtlar `IMemoryCache` ile cache'lenir (varsayılan 15 dk; haber 10 dk, hava 20 dk).
- Servis erişilemezse **örnek veri** döner (`isLive=false`), dashboard bozulmaz; frontend "Örnek" etiketi gösterir.
- `force=true` (arayüzdeki **Yenile**) cache'i atlar.
- Konum: **Ayarlar → Site Bilgileri** içindeki il/ilçe combo, harita seçici veya enlem/boylam. Koordinatlar kaydedildiğinde hava durumu cache'i temizlenir; dashboard'daki sıcaklık/5 günlük tahmin anında yeni konuma göre gelir. Koordinat yoksa il/ilçe üzerinden Open-Meteo geocoding kullanılır.

### Yapılandırma (`appsettings.json`)
```json
"Integrations": {
  "CacheMinutes": 15,
  "Currency": { "Url": "https://www.tcmb.gov.tr/kurlar/today.xml", "Codes": ["USD","EUR","GBP"] },
  "Weather": { "ForecastUrl": "https://api.open-meteo.com/v1/forecast", "GeocodeUrl": "https://geocoding-api.open-meteo.com/v1/search" },
  "News": { "MaxItems": 8, "Feeds": [
    { "Name": "NTV Ekonomi", "Url": "https://www.ntv.com.tr/ekonomi.rss" },
    { "Name": "BBC Türkçe", "Url": "https://feeds.bbci.co.uk/turkce/rss.xml" },
    { "Name": "NTV Türkiye", "Url": "https://www.ntv.com.tr/turkiye.rss" }
  ] }
}
```

> Not: TCMB/Open-Meteo/RSS servisleri ücretsizdir. İleride haber için API key gerektiren sağlayıcıya geçilirse anahtar `Integrations:News:ApiKey` gibi bir ortam değişkeninde tutulmalıdır.

## 11. Çoklu Site ve Parametrik Marka

Her site kendi kimliğiyle yayına alınabilir:

| Alan | Açıklama |
|---|---|
| Logo | PNG/JPG/WEBP/SVG, maks. 5 MB |
| Kapak görseli | Giriş ekranının sol paneli (maks. 5 MB) |
| Ana / vurgu rengi | Ant Design tema token'ları ve sidebar menü seçimi |
| Slogan, giriş başlığı/açıklaması, karşılama metni | Giriş ekranı metinleri |
| Destek e-posta / telefon / adres / web | Giriş ekranı ve alt bilgi |

### Site çözümleme
1. `?site=MARMARA` sorgu parametresi
2. Alt alan adı: `marmara.villasite360.com` (API `Host` başlığından çözer)
3. `localStorage` (son seçilen site)
4. Hiçbiri yoksa varsayılan aktif site

Giriş ekranında birden fazla aktif site varsa **site seçici** görünür. Seçilen site kodu login isteğine gönderilir; kullanıcı yalnızca o sitede aranır. Yanlış sitede giriş denemesi `401` döner.

### Ayarlar
- **Ayarlar → Marka / Giriş Ekranı** (`settings.manage`): renkler, metinler, logo/kapak yükleme, canlı önizleme.
- Yüklenen görseller yerel dosya deposunda tutulur; veritabanında metadata saklanır.
- Kaydetme/yükleme sonrası tema ve giriş ekranı anında güncellenir (TanStack Query invalidation).
- Demo siteler: **VS360** (yeşil) ve **MARMARA** (mavi).

> Sonraki adım: SuperAdmin için site oluşturma sihirbazı ve site değiştirici (provisioning).

## 12. Kullanıcı, Rol ve Yetki Yönetimi

### Kullanıcılar (`Ayarlar → Kullanıcılar`)
- Site kapsamlı listeleme; ad, e-posta, kullanıcı adı, roller, bağlı villa, son giriş ve durum.
- **Yeni Kullanıcı** / düzenleme / pasife alma; düzenlemede opsiyonel parola sıfırlama.
- Rol seçimi kullanıcının göreceği menü ve panelleri belirler; roller çoklu seçilebilir.
- Kullanıcı adı ve e-posta site bazında benzersizdir.

### Roller ve Yetkiler (`Ayarlar → Roller ve Yetkiler`)
- Her rol kartında **üyeler**, yetki sayısı ve ilk yetkiler görünür.
- **Yetkiler**: gruplanmış izin listesi (Genel, Site, Sakinler, Finans, Operasyon, İletişim, Raporlama, Yönetim) ve grup bazlı tümünü seç.
- **Kullanıcılar**: role atanacak site kullanıcılarını tek ekrandan işaretleme.
- **Yeni Rol**: özel rol oluşturma; özel roller site kapsamlıdır (başka sitede görünmez).
- Sistem rolleri varsayılan şablonlardır; yalnızca **SuperAdmin** yetkilerini değiştirebilir.
- Yetki değişikliği oturumu yeniler (refresh token rotasyonu); menü anında güncellenir.

### Yetki güvenlik kuralları
- `permission` bazlı API doğrulaması; menü gizleme tek başına yeterli değildir.
- Kullanıcı yalnızca kendi sitesindeki kullanıcıları/rolleri görür.
- SiteManager, sahip olmadığı yetkileri içeren rolü atayamaz veya yetki ekleyemez (privilege escalation engeli).
- SuperAdmin / SitePresident rolleri yalnızca SuperAdmin tarafından atanır.
- Sistemde en az bir aktif SuperAdmin kalması zorunludur.

### Konum seçimi (`Ayarlar → Site Bilgileri`)
- **81 il / 973 ilçe** combo kutusu; il seçimi koordinatları otomatik doldurur.
- İlçe seçiminde OpenStreetMap/Nominatim ile koordinat hassaslaştırılır.
- **Haritadan Seç**: Leaflet + OpenStreetMap üzerinde tıklayarak konum; enlem/boylam forma yazılır.
- Kaydedilen koordinat hava durumu entegrasyonunda kullanılır.

## 13. GitHub Deposu

Proje **https://github.com/selahattingurer/VillaSite360** deposuna bağlıdır. Yerel repo, `.gitignore` ve CI iş akışı hazırdır; `main` branch'i `githubRepo` remote'una push edilmiştir.

```bash
cd C:\VillaSite360
git remote -v                 # origin ve githubRepo aynı depoyu gösterir
git push                      # upstream: githubRepo/main
```

`origin` ve `githubRepo` aynı adresi gösterir. Yeni değişiklikler için `git add . && git commit -m "..." && git push` yeterlidir.

Ayrıntılı kimlik doğrulama/SSH notları: [`docs/GITHUB.md`](docs/GITHUB.md).

## 14. Bilinen Sınırlar / Sonraki Adımlar

- Online ödeme, SMS/WhatsApp/e-posta gönderimi ve muhasebe fişi entegrasyonu kapsam dışı (altyapı ayrık).
- Dosya depolama yerel; `IFileStorage` implementasyonu ile S3/Azure Blob'a geçilebilir.
- Çoklu site: marka, site seçici ve site bazlı giriş hazır; yeni site provisioning (SuperAdmin sihirbazı) ve site değiştirici sonraki sürümde.
- Otomatik testler: bu sürümde curl tabanlı smoke + UAT senaryoları mevcut; xUnit/Playwright katmanları sonraki sprint.
- EF migration yerine `EnsureCreated` kullanılıyor; üretim öncesi migration'a geçiş önerilir.
- Dashboard sorguları 251 villa ölçeği için optimize; büyük veride read model/cache eklenmeli.

## 15. Lisans

Dahili proje / demo amaçlıdır.
