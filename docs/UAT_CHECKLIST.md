# VillaSite360 – UAT Kontrol Listesi

Doküman §14.2'deki MVP senaryolarının bu sürümdeki karşılığı.

| ID | Senaryo | Beklenen | Durum | Nasıl test edilir |
|---|---|---|---|---|
| UAT-01 | Yetkili giriş / yetkisiz giriş | 401/403 + login log | ✅ | Yanlış parola ile giriş → 401; `LoginLog` tablosu |
| UAT-02 | 251 villayı listeleme | VillaNo site içinde tekil, toplam 251 | ✅ | `GET /villas?pageSize=1` → `totalCount=251`; aynı no ile POST → 409 |
| UAT-03 | Bir villaya birden fazla malik + hisse | Hisse toplamı ≤ %100, tarihsel kayıt | ✅ | Villa detay → Malik Ekle; %60+%60 denemesi → 409 |
| UAT-04 | Kiracı atama ve çıkış | Aktif kiracı + geçmiş dönem | ✅ | Villa detay → Kiracı Ekle → Sonlandır; dönem geçmişte kalır |
| UAT-05 | 251 villaya aidat önizleme + üretim | Mükerrer borç yok, özet rapor | ✅ | Aidat → Üret → önizleme (251) → onay → `createdCount` |
| UAT-06 | Tam ve kısmi tahsilat | Bakiye + açık borç dağılımı tutarlı | ✅ | Tahsilat Al → FIFO önizleme; kısmi tutar gir |
| UAT-07 | Tahsilat iptali | Ters kayıt, geçmiş korunur | ✅ | Tahsilat → İptal → gerekçe; ekstrede IADE satırı |
| UAT-08 | Gelir/gider + dashboard | Tarih aralığı ve kasa/banka tutarlı | ✅ | Gelir-Gider → ekle → dashboard KPI yenilenir |
| UAT-09 | Yetkisiz villa ekstresi | API 403, veri sızmaz | ✅ | `malik@...` ile `/villas/5` → 403 (smoke test) |
| UAT-10 | Yedek geri yükleme | RPO/RTO ölçümü | ⏳ | `villasite360.db` dosya yedeği + restore tatbikatı |

| UAT-11 | Site genel görünüm planı | 38 sıra · 251 ev görünür, tıklanınca villa bilgisi açılır | ✅ | `/site-map` |
| UAT-12 | Numaraya göre arama | Villa no veya malik adıyla arama, ilgili eve kaydırma | ✅ | Üst arama → A005 |
| UAT-13 | Numara eşleştirme | Boş yuva → villa seç → numara yaz → planda görünür | ✅ | Düzenleme modu → boş ev |
| UAT-14 | Sıra düzenleme | Sıra sürükleme, dönüş, yuva sayısı, silme | ✅ | Düzenleme modu → tutamaç/dişli |
| UAT-15 | Parametrik yerleşim | Blok/bina/ev sayısına göre plan yeniden üretilir; villa sayısı korunur | ✅ | Yerleşim Kurulumu → 3 blok, 15/12/11 bina, 7 ev |
| UAT-16 | Ortak alan yönetimi | Havuz/market vb. eklenir, taşınır, boyutlandırılır, silinir | ✅ | Ortak Alan → ekle → sürükle → kaydet |
| UAT-17 | Bina yer değiştirme | Bir bina diğerinin üzerine bırakılınca konumlar yer değiştirir | ✅ | Düzenleme → bina tutamacı → diğer binaya bırak |
| UAT-18 | Tesis paleti | Futbol/basketbol/tenis vb. sürükle-bırak veya tıkla eklenir; döndürme/boyutlandırma çalışır | ✅ | Tesis Paleti → karta tıkla veya haritaya sürükle |
| UAT-19 | Dış veri panosu | TCMB kurları, 5 günlük hava, güncel haberler görünür; servis yoksa örnek veri + etiket | ✅ | Dashboard → Günün Nabzı → Yenile |
| UAT-20 | Site konumu | Ayarlar'da enlem/boylam değişince hava durumu o konuma göre gelir | ✅ | Ayarlar → Site Bilgileri |
| UAT-21 | Site bazlı giriş | MARMARA seçilince mavi tema ve Marmara metinleri; VS360 hesabı 401 | ✅ | Giriş → site seçici |
| UAT-22 | Parametrik marka | Logo/kapak yükleme, renk ve metin değişimi anında giriş ekranına yansır | ✅ | Ayarlar → Marka / Giriş Ekranı |
| UAT-23 | Kullanıcı yönetimi | Kullanıcı oluşturma, rol atama, parola sıfırlama ve pasife alma | ✅ | Ayarlar → Kullanıcılar |
| UAT-24 | Rol/yetki yönetimi | Rol üyeleri görünür; yetkiler gruplu düzenlenir; özel rol site kapsamlı | ✅ | Ayarlar → Roller ve Yetkiler |
| UAT-25 | Konum seçimi | İl/ilçe combo, geocode ve haritadan tıklama koordinatı günceller | ✅ | Ayarlar → Site Bilgileri → Haritadan Seç |
| UAT-26 | Talep durum özeti | Açık + Atandı + İşlemde + Tamamlandı + İptal = Toplam | ✅ | Talepler → üst kartlar (3+2+3+3+1=12) |
| UAT-27 | Hava durumu konumu | Site ili/ilçesi veya koordinatı değişince dashboard hava durumu yeni konuma göre gelir | ✅ | Ayarlar → Site Bilgileri → Kaydet → Dashboard |

## Ek kontroller

- [x] JWT refresh rotasyonu ve iptal
- [x] SuperAdmin tüm modüller
- [x] Portal kullanıcısı yalnızca kendi villası
- [x] Aidat üretiminde mükerrer atlama
- [x] Tahsilat idempotency (`Idempotency-Key`)
- [x] Soft delete + audit log
- [x] Excel borçlu listesi export
- [x] Doküman yükleme/indirme (tür + boyut kontrolü)
- [x] Bakım gecikme/yaklaşma uyarıları
- [x] Talep durum akışı + memnuniyet puanı
- [x] Yerleşim planı: sıra taşıma, otomatik yerleşim, uydu/şematik görünüm
- [x] Plan üzerinden villa numarası ve cari hesap kodu güncelleme

## Otomatik smoke

```bash
bash scripts/smoke-test.sh http://localhost:5080
```
