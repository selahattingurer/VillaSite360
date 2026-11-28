@echo off
echo VillaSite360 demo veritabani sifirlaniyor...
cd /d "%~dp0.."
taskkill /F /IM VillaSite360.Api.exe > nul 2>&1
timeout /t 2 /nobreak > nul
if exist "src\VillaSite360.Api\villasite360.db" del /Q "src\VillaSite360.Api\villasite360.db"
if exist "src\VillaSite360.Api\villasite360.db-shm" del /Q "src\VillaSite360.Api\villasite360.db-shm"
if exist "src\VillaSite360.Api\villasite360.db-wal" del /Q "src\VillaSite360.Api\villasite360.db-wal"
if exist "src\VillaSite360.Api\Storage\documents" rmdir /S /Q "src\VillaSite360.Api\Storage\documents"
echo Tamamlandi. API'yi yeniden baslattiginizda ornek veriler olusturulacak.
pause
