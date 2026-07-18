@echo off
setlocal

cd /d "%~dp0.."

echo.
echo ==========================================
echo  Publicando mensagem no Pub/Sub Emulator
echo  Modo: no-build / no-launch-profile
echo ==========================================
echo.

set PUBSUB_EMULATOR_HOST=localhost:8085
set PUBSUB_PROJECT_ID=local-project

dotnet run ^
  --no-build ^
  --no-launch-profile ^
  --project ".\src\PubSubDockerDemo.Console\PubSubDockerDemo.Console.csproj" ^
  -- publish

if errorlevel 1 (
    echo.
    echo ERRO: falha ao publicar a mensagem.
    echo.
    echo Possiveis causas:
    echo - O projeto ainda nao foi compilado nenhuma vez.
    echo - O Pub/Sub Emulator nao esta rodando.
    echo - O worker esta usando uma versao antiga do binario.
    echo.
    echo Se for a primeira execucao, pare o worker no Visual Studio,
    echo faca Build/Rebuild da solution, rode o worker novamente e depois execute este script.
    echo.
    pause
    exit /b 1
)

echo.
echo Publish finalizado com sucesso.
echo.
pause
