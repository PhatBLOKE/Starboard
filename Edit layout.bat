@echo off
rem Opens the layout editor in the panel's own browser profile, so what you save is what the panel uses.
rem Move a panel: drag it. Resize: drag its bottom-right corner. Tap a panel to change it on the right.
rem Add gauge / Add panel, pick an Activity (Flight, On foot, EVA, Pre-flight), then Save.
rem Make a layout per ship with New layout and type part of the ship name it is for.
rem Voice... picks the callout personality, Windows voice, speed, pitch, volume and which callouts you hear.
rem If the panel is already open it updates when you Save; if not, it picks the layout up next time it starts.
set STYLE=holo
set SIZE=m
set "HERE=%~dp0"
set "PAGE=file:///%HERE:\=/%index.html?edit&demo&style=%STYLE%&size=%SIZE%"
set "PROFILE=%LOCALAPPDATA%\SpaceSimPit\panel-profile"
start "" "%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe" --user-data-dir="%PROFILE%" --no-first-run --start-maximized --app="%PAGE%"
