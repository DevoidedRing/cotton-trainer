@echo off
setlocal
cd /d "%~dp0"
set VERSION=1.0.1
set OUT=release\Cotton Trainer
if exist "%OUT%" rmdir /s /q "%OUT%"
dotnet publish "src\CottonTrainer\CottonTrainer.csproj" -c Release -o "%OUT%" -p:Version=%VERSION% || exit /b 1
copy /y "src\CottonTrainer\README.txt" "%OUT%\README.txt" >nul || exit /b 1
powershell -NoProfile -Command "Compress-Archive -Path '%OUT%' -DestinationPath 'release\Cotton-Trainer-%VERSION%.zip' -Force" || exit /b 1
echo OK release\Cotton-Trainer-%VERSION%.zip
