@echo off
title VillaSite360 Web
cd /d "%~dp0..\web"
if not exist node_modules (
  echo Bagimliliklar kuruluyor...
  call npm install
)
echo VillaSite360 Web baslatiliyor... (http://localhost:5173)
npm run dev
pause
