@echo off
setlocal

cd /d "%~dp0.."

echo.
echo ==========================================
echo  Pub/Sub Emulator - Docker Compose
echo ==========================================
echo.

docker compose up -d pubsub-emulator

echo.
echo Emulator iniciado.
echo Porta esperada: localhost:8085
echo.
pause
