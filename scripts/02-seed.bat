@echo off
setlocal

cd /d "%~dp0.."

echo.
echo ==========================================
echo  Criando Topic e Subscription no Emulator
echo ==========================================
echo.

set PUBSUB_EMULATOR_HOST=localhost:8085
set PUBSUB_PROJECT_ID=local-project

dotnet run ^
  --no-launch-profile ^
  --project ".\src\PubSubDockerDemo.Console\PubSubDockerDemo.Console.csproj" ^
  -- seed

if errorlevel 1 (
    echo.
    echo ERRO: falha ao executar o seed.
    echo.
    pause
    exit /b 1
)

echo.
echo Seed finalizado com sucesso.
echo.
pause
