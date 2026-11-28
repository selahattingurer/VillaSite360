@echo off
echo VillaSite360 API ve Web baslatiliyor...
start "VillaSite360 API" cmd /k "%~dp0start-api.cmd"
timeout /t 6 /nobreak > nul
start "VillaSite360 Web" cmd /k "%~dp0start-web.cmd"
timeout /t 3 /nobreak > nul
start http://localhost:5173
