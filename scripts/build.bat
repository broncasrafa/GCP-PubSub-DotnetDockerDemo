@echo off
setlocal

cd /d "%~dp0.."

dotnet restore
dotnet build

pause
