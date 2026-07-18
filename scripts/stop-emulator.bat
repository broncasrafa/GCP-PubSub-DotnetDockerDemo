@echo off
setlocal

cd /d "%~dp0.."

echo.
echo ==========================================
echo  Parando Pub/Sub Emulator
echo ==========================================
echo.

docker compose down

echo.
echo Emulator parado.
echo.
pause
