@echo off
setlocal
set "APP=%~dp0EduManager.UI.exe"
if not exist "%APP%" set "APP=%~dp0Windows\EduManager.UI.exe"
if not exist "%APP%" set "APP=%~dp0artifacts\EduManager-2.0-win-x64\EduManager.UI.exe"
if exist "%APP%" (
    start "" "%APP%"
    exit /b 0
)
pushd "%~dp0"
dotnet run --project EduManager.UI --configuration Release
if errorlevel 1 pause
popd
