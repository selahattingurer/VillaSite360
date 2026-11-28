@echo off
title VillaSite360 API
cd /d "%~dp0..\src\VillaSite360.Api"
echo VillaSite360 API baslatiliyor... (http://localhost:5080)
dotnet run --urls http://localhost:5080
pause
