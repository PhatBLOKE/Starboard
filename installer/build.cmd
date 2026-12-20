@echo off
rem Builds the app and the installer. Needs the .NET 10 SDK and NSIS (makensis on PATH).
cd /d "%~dp0"
dotnet publish ..\app -c Release -o ..\app\out || exit /b 1
rmdir /s /q files 2>nul
mkdir files\web\voices
copy /y "..\app\out\Starboard.exe" files\ >nul
copy /y ..\README.md files\ >nul & copy /y ..\LICENSE files\ >nul & copy /y ..\panel.ico files\ >nul
copy /y ..\ABOUT.txt files\ >nul & copy /y ..\app\proto\LICENSE-RSI.txt files\ >nul
copy /y ..\index.html files\web\ >nul & copy /y ..\config.example.js files\web\ >nul & copy /y ..\voices\README.txt files\web\voices\ >nul
makensis setup.nsi
