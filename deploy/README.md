# VillaSite360 – Docker

```bash
# .env
JWT_KEY=cok-uzun-ve-gizli-bir-anahtar-32-karakterden-fazla-olmali

docker compose up -d --build
```

- Web: http://localhost:8081
- API: http://localhost:5080 (yalnızca web container'ından erişilir; test için port ekleyin)
- SQLite verisi `api-data`, dokümanlar `api-storage` volume'ünde tutulur.

> Not: Docker dosyaları örnek üretim iskeletidir. Üretimde SQL Server servisi, secret manager,
> TLS sonlandırma, yedekleme ve izleme (Seq/OpenTelemetry) ayrıca yapılandırılmalıdır.
