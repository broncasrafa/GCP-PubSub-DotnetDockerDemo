@echo off
setlocal

cd /d "%~dp0.."

echo.
echo ==========================================
echo  Worker Consumer - Pub/Sub Emulator Local
echo ==========================================
echo.

set PUBSUB_EMULATOR_HOST=localhost:8085
set PUBSUB_PROJECT_ID=local-project

dotnet run --project ".\src\PubSubDockerDemo.Console\PubSubDockerDemo.Console.csproj" -- worker

echo.
echo Worker finalizado.
echo.
pause
