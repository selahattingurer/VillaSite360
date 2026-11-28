# VillaSite360 – Mimari ve İş Kuralları

## 1. Katmanlar

| Katman | Sorumluluk | Örnek |
|---|---|---|
| Domain | Entity, enum, temel kurallar; dış bağımlılık yok | `Villa`, `Due`, `AccountTransaction`, `BaseEntity` |
| Application | DTO, servis sözleşmeleri, iş akışları, yetki kataloğu | `VillaService`, `DueService`, `CollectionService` |
| Infrastructure | EF Core eşlemeleri, seed, JWT, hash, dosya deposu | `ApplicationDbContext`, `DbInitializer`, `JwtTokenService` |
| Api | HTTP sözleşmesi, yetkilendirme, hata standardı | Controller'lar, `PermissionPolicyProvider`, `ExceptionHandlingMiddleware` |

Servisler `IApplicationDbContext` üzerinden çalışır; böylece Application katmanı Infrastructure'a bağımlı olmadan EF Core ile konuşur.

## 2. Veri Modeli (özet)

```
Site 1─1 SitePlan 1─N SitePlanRow 1─N SitePlanUnit N─1 Villa
Site 1─N Block 1─N Villa
Villa 1─N VillaOwner N─1 Owner
Villa 1─N VillaTenant N─1 Tenant
Villa 1─N Account (AccountType: Villa | Owner | Tenant | CommonArea)
Account 1─N AccountTransaction N─1 TransactionType
DueDefinition 1─N Due N─1 Villa / Account
Collection 1─N CollectionAllocation N─1 Due
CashAccount/BankAccount 1─N Income/Expense/Collection
Employee 1─N LeaveRequest / AdvanceRequest / Ticket / Asset
Asset 1─N MaintenancePlan 1─N MaintenanceRecord
Ticket 1─N TicketHistory
Announcement 1─N AnnouncementRead
User N─N Role N─N Permission
```

Yerleşim planı: `SitePlan` (tuval ölçüsü, arka plan modu, ızgara boyutu, snap/grid ayarları), `SitePlanRow` (bina adı, blok, x/y, dönüş, ev ölçüsü), `SitePlanUnit` (bina içi sıra no, villa eşleşmesi), `SitePlanObject` (havuz, market, sosyal tesis gibi ortak alan; tür, ad, konum, boyut, renk). Bir villa yalnızca bir yuvada olabilir; servis katmanı taşıma/çakışma kontrolünü yapar. Parametrik üretim `POST /site-map/generate` ile blok/bina/ev sayılarına göre sıraları yeniden kurar; son bina bloktaki villa sayısına göre kısalır. `POST /site-map/rows/{id}/swap` iki binanın konum/dönüş/sıra değerlerini atomik olarak değiştirir.

Denetim: `AuditLog` (append-only), `LoginLog`, ortak `BaseEntity` alanları, soft delete.

## 3. Finansal Akış

### 3.1 Bakiye
```
Bakiye(account) = OpeningBalance + Σ DebitAmount − Σ CreditAmount
Pozitif bakiye = villanın/sakinin borcu
```

### 3.2 Aidat üretimi
1. Tanım oluşturulur (ad, tutar, dönem, vade, kapsam).
2. `GET /due-definitions/{id}/preview` hedef villaları ve mükerrerleri döner.
3. `POST /due-definitions/{id}/generate`:
   - Kapsam çözümlenir (aktif villalar / blok / seçili).
   - `DueDefinitionId + VillaId` mevcutsa atlanır.
   - `Due` + `AccountTransaction(DEBIT)` yazılır, `IsGenerated = true`.
   - Transaction commit/rollback; sonuç raporu döner.

### 3.3 Tahsilat
1. Tutar, tarih, yöntem, kasa/banka doğrulanır.
2. `Idempotency-Key` varsa aynı anahtar döner.
3. Açık borçlar vadeye göre sıralanır.
4. Manuel dağıtım varsa önce onlar, kalan tutar FIFO.
5. Her dağıtım `CollectionAllocation`, borç `PaidAmount`/`Status` güncellenir.
6. `AccountTransaction(CREDIT)` yazılır; makbuz no üretilir.
7. Dağıtılamayan tutar **avans** olarak kalır (ekstrede görünür).

### 3.4 İptal
- Orijinal tahsilat silinmez.
- `IADE` türünde `DEBIT` ters kayıt yazılır.
- Dağıtımlar geri alınır; borçlar Open/PartiallyPaid/Paid olarak yeniden hesaplanır.
- `Status = Cancelled`, gerekçe + tarih + kullanıcı saklanır.

### 3.5 Gecikme faizi
```
gün = (bugün − vade) − graceDays
faiz = (tutar − ödenen) × (aylıkOran / 100) × (gün / 30)
```
Sadece fark kadar hareket yazılır; tekrar çalıştırma mükerrer üretmez.

## 4. Yetkilendirme

- JWT claim'leri: `sub`, `name`, `email`, `siteId`, `villaId?`, `role`, `perm` (çoklu).
- `HasPermissionAttribute` + dinamik `PermissionPolicyProvider` → `perm:<code>` policy.
- SuperAdmin tüm izinlere sahiptir.
- Servisler ayrıca `SiteId` ve portal kullanıcısı için `VillaId` kapsamını doğrular (defense in depth).

### Rol → izin özeti
| Rol | Kapsam |
|---|---|
| SuperAdmin | Tümü |
| SitePresident | Gözetim, rapor, onay, ayarlar |
| SiteManager | Operasyon + sakin + talep + demirbaş |
| Accounting | Cari, aidat, tahsilat, gelir-gider |
| Security | Talep/güvenlik, sakin görüntüleme |
| Owner / Tenant | Portal: kendi carisi, duyuru, talep, doküman |

## 4.1 Dış Veri Entegrasyonları

- `IExternalDataService` (Application) / `ExternalDataService` (Infrastructure) üç kaynağı birleştirir: TCMB XML, Open-Meteo JSON, RSS/Atom.
- `HttpClientFactory` ile 18 sn timeout; her kaynak kendi try/catch bloğunda çalışır.
- `IMemoryCache`: döviz 15 dk, hava 20 dk, haber 10 dk (fallback 2-3 dk).
- Hata durumunda `IsLive=false` örnek veri döner; dashboard bağımlılığı kırılmaz.
- Site koordinatı `Site.Latitude/Longitude`; yoksa Open-Meteo geocoding (il/ilçe).
- Endpoint: `GET /api/v1/integrations/dashboard-pulse?force=true` (dashboard.view izni).

## 4.2 Çoklu Site Markası

- `SiteBranding`: 1-1 site; renkler, metinler, logo/kapak yolu ve içerik tipleri.
- Public API (`AllowAnonymous`): `GET /api/v1/public/site-branding?code=&host=`, `GET /api/v1/public/sites`, görsel stream uçları.
- Site çözümleme sırası: `code` → alt alan adı (`Host`) → ilk aktif site.
- Admin API (`settings.manage`): marka CRUD + görsel yükleme (5 MB, png/jpg/webp/svg).
- `User` e-posta/kullanıcı adı benzersizliği `(SiteId, Email)` ve `(SiteId, UserName)` olarak site bazına indirildi; login `siteCode` ile filtrelenir.
- Frontend `ThemeProvider` public markayı çeker, Ant Design token'larını ve sidebar kimliğini dinamik uygular.

## 4.3 Rol, Yetki ve Konum

- `Role.SiteId` null ise sistem rolü (paylaşılan şablon), dolu ise siteye özel rol.
- `RolePermission` üzerinden izin seti; menü görünürlüğü aynı `permission` kodlarıyla filtrelenir.
- Rol atama/yetki düzenleme `users.manage`; sistem rolleri yalnızca SuperAdmin tarafından düzenlenir.
- Yetki yükseltme koruması: aktör sahip olmadığı izinleri role ekleyemez veya rolü atayamaz.
- İl/ilçe listesi `web/src/data/turkey.ts` (81 il, 973 ilçe); harita `react-leaflet` + OSM.
- Adres → koordinat: `GET /api/v1/public/geocode?query=` (Nominatim, 7 gün cache).

## 5. Hata Standardı

```json
{
  "type": "https://api.villasite360.local/problems/409",
  "title": "Conflict",
  "status": 409,
  "detail": "Bu villa numarası zaten kayıtlı.",
  "traceId": "00-...",
  "errors": { "villaNo": ["Villa numarası zorunludur."] }
}
```

## 6. Listeleme Standardı

```
GET /api/v1/villas?page=1&pageSize=20&sortBy=villaNo&sortDirection=asc&search=A0&blockId=1
```

```json
{ "items": [], "page": 1, "pageSize": 20, "totalCount": 251, "totalPages": 13 }
```

## 7. Performans Notları

- Liste uçlarında sunucu taraflı sayfalama; dashboard için 6 aylık agregasyon.
- SQLite'ta `decimal` sıralaması için `double` dönüşümü; SQL Server'da `decimal(18,2)`.
- Önerilen indeksler: `Villa(SiteId, VillaNo)`, `AccountTransaction(AccountId, TransactionDate)`, `Due(VillaId, Period)`, `Ticket(SiteId, Status, OpenDate)`, `AuditLog(TableName, RecordId, CreatedDate)`.
- Büyük veri hacminde: read model / günlük özet tabloları, rapor sorgularını ayrı replikadan okuma.

## 8. Test Stratejisi (öneri)

| Katman | Kapsam |
|---|---|
| Unit | Faiz hesabı, FIFO dağıtım, bakiye, hisse kontrolü |
| Integration | EF + SQLite/SQL Server, transaction, unique constraint |
| API | Auth, permission (401/403), validation, pagination |
| UI | Form doğrulama, filtre, PermissionGuard |
| E2E/UAT | Doküman §14.2 senaryoları (UAT-01 … UAT-10) |
