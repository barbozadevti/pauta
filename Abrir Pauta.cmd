@echo off
chcp 65001 >nul
title Pauta

rem Se o Pauta ja estiver rodando, so abre o navegador.
powershell -NoProfile -Command "try { Invoke-WebRequest http://localhost:5200/api/categorias -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }"
if %errorlevel%==0 (
  start "" http://localhost:5200
  exit /b
)

cd /d "%~dp0src\Pauta.Api"
echo.
echo   Pauta - iniciando o servidor...
echo   O navegador abre sozinho quando estiver pronto.
echo   Para encerrar, feche esta janela.
echo.
dotnet run --no-launch-profile -- --urls http://localhost:5200 --AbrirNavegador=true
if errorlevel 1 pause
