@echo off
setlocal

cd /d "%~dp0.."

echo.
echo ==========================================
echo  PubSubDockerDemo.Api
echo ==========================================
echo.

set ASPNETCORE_ENVIRONMENT=Development
set DOTNET_ENVIRONMENT=Development
set PUBSUB_EMULATOR_HOST=127.0.0.1:8085
set PUBSUB_PROJECT_ID=local-project
set PubSub__UseEmulator=true
set PubSub__ProjectId=local-project
set PubSub__TopicId=pedido-criado-topic
set PubSub__SubscriptionId=pedido-criado-worker-sub
set PubSub__EmulatorHost=127.0.0.1:8085

dotnet run --project ".\src\PubSubDockerDemo.Api\PubSubDockerDemo.Api.csproj"

echo.
echo API finalizada.
echo.
pause
