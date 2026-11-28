# GitHub'a Bağlama (selahattingurer)

Hedef depo: **https://github.com/selahattingurer/VillaSite360**

> Bu proje yerel olarak `git init` ile hazırlandı, `.gitignore` ve CI eklendi.
> `main` branch'i **githubRepo** remote'u ile `https://github.com/selahattingurer/VillaSite360` deposuna push edildi.
> `origin` ve `githubRepo` aynı adresi gösterir; günlük kullanımda `git push` yeterlidir.

## 0) Mevcut durum

```bash
cd C:\VillaSite360
git remote -v
git status
git push          # githubRepo/main'e gönderir
```

Aşağıdaki adımlar yeni bir makinede/clone'da kimlik doğrulama için saklanmıştır.

## 1) GitHub'da boş depo oluşturun

1. https://github.com/new adresine gidin.
2. Repository name: `VillaSite360`
3. Public/Private seçin.
4. **"Add a README file" işaretlemeyin** (boş depo ilk push için daha kolaydır).
5. Create repository.

Depo zaten oluşturulduysa bu adımı atlayın.

## 2) Yerel kontrol

```bash
cd C:\VillaSite360
git remote -v
git status
```
`origin  https://github.com/selahattingurer/VillaSite360.git` görülmelidir.

## 3) Kimlik doğrulama (birini seçin)

### A) GitHub Desktop (en kolay)
1. GitHub Desktop uygulamasını açın ve hesabınızla giriş yapın.
2. File → Add local repository → `C:\VillaSite360`.
3. "Publish repository" veya "Push origin" butonuna basın.

### B) Kişisel erişim anahtarı (PAT) ile HTTPS
1. GitHub → Settings → Developer settings → **Personal access tokens → Fine-grained tokens**.
2. Generate new token:
   - Repository access: `VillaSite360`
   - Permissions → Contents: **Read and write**
3. Terminalde:
```bash
cd C:\VillaSite360
git push -u origin main
```
Kullanıcı adı: `selahattingurer` · Şifre: **üretilen token**
Windows Kimlik Yöneticisi token'ı saklar, sonraki push'larda sormaz.

### C) SSH anahtarı
```bash
ssh-keygen -t ed25519 -C "selahattingurer@users.noreply.github.com"
# Enter, Enter, Enter
type %USERPROFILE%\.ssh\id_ed25519.pub
```
Çıkan anahtarı GitHub → Settings → SSH and GPG keys → New SSH key olarak ekleyin.
```bash
cd C:\VillaSite360
git remote set-url origin git@github.com:selahattingurer/VillaSite360.git
git push -u origin main
```

### D) GitHub CLI (varsa)
```bash
winget install --id GitHub.cli
gh auth login
cd C:\VillaSite360
gh repo create selahattingurer/VillaSite360 --public --source=. --remote=origin --push
```

## 4) İlk push

```bash
cd C:\VillaSite360
git push -u origin main
```

## 5) Sonraki güncellemeler

```bash
cd C:\VillaSite360
git add .
git commit -m "feat: dashboard dış veri entegrasyonları"
git push
```

## 6) Neler commit edilmez?

`.gitignore` sayesinde şunlar depoya girmez:
- `bin/`, `obj/`, `node_modules/`, `web/dist/`
- SQLite veritabanı (`*.db`) ve yüklenen dosyalar (`src/VillaSite360.Api/Storage/`)
- log, geçici ve IDE dosyaları

Üretim sırları (JWT anahtarı, veritabanı parolası) `appsettings.json` yerine ortam değişkeni / secret manager ile verilmelidir.

## 7) Sık karşılaşılan durumlar

| Durum | Çözüm |
|---|---|
| `Authentication failed` | PAT süresi/scope'u kontrol edin; GitHub Desktop ile giriş yapın |
| `remote origin already exists` | `git remote set-url origin https://github.com/selahattingurer/VillaSite360.git` |
| `failed to push some refs` | Depoda README varsa: `git pull --rebase origin main` sonra `git push` |
| Yanlış kullanıcı adı | `git remote set-url origin https://github.com/<dogru-kullanici>/VillaSite360.git` |
| Büyük dosya uyarısı | `git rm --cached <dosya>` ve `.gitignore`'a ekleyin |
