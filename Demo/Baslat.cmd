@echo off
setlocal
cd /d "%~dp0"
set "app=..\HalisahaRezervasyon\bin\Demo\HalisahaDemo.exe"
if exist "%app%" goto run
dotnet build ..\HalisahaRezervasyon\HalisahaRezervasyon.csproj -c Release -v:q "-p:CustomAfterMicrosoftCommonTargets=%~dp0Demo.targets" -p:StartupObject=HalisahaRezervasyon.Demo -p:AssemblyName=HalisahaDemo -p:OutputPath=bin/Demo/
if errorlevel 1 (
    pause
    exit /b 1
)
:run
start "" "%app%"
