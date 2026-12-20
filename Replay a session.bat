@echo off
rem Replays sessions the panel recorded. Recordings live in the panel's own browser profile,
rem so close the panel first (click it, Alt+F4), then run this.
rem In the window: pick a session, play, change speed, scrub, Export to a .json file or Import one.
set STYLE=holo
set SIZE=m
set "HERE=%~dp0"
set "PAGE=file:///%HERE:\=/%index.html?replay&style=%STYLE%&size=%SIZE%"
set "PROFILE=%LOCALAPPDATA%\SpaceSimPit\panel-profile"
start "" "%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe" --user-data-dir="%PROFILE%" --no-first-run --start-maximized --app="%PAGE%"
