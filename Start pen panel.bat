@echo off
rem SpaceSimPit status panel on the pen display.
rem Settings for voice, lights, dimming and recording: copy config.example.js to config.js.
rem Move, resize, add or remove panels and gauges: run "Edit layout.bat" (saves into the same profile).
rem Start this BEFORE Star Citizen. Nothing on the panel takes clicks. Close it: click it, then Alt+F4.
rem
rem PANEL_X = left edge of the pen display in Windows' desktop layout.
rem   To the RIGHT of a 2560-wide main monitor: 2560. To the LEFT: -2560.
rem   Settings > System > Display shows the layout.
set PANEL_X=2560
set PANEL_Y=0

rem FEED: demo for the sample feed now; later  bridge=ws://localhost:8790/pit
set FEED=demo

rem Look. Try them first: open index.html?pick in a normal browser, choose, then "Copy launcher lines".
rem STYLE:  holo  crt  mfd  glass  industrial
rem COLOUR: default  cyan  amber  green  red  violet  white  orange  yellow  blue
rem SIZE:   s  m  l  xl  xxl   (text size; xl and xxl keep the gauges the same and grow the text)
set STYLE=holo
set COLOUR=default
set SIZE=m

set "OPTS=%FEED%&style=%STYLE%&size=%SIZE%"
if /i not "%COLOUR%"=="default" set "OPTS=%OPTS%&colour=%COLOUR%"

set "HERE=%~dp0"
set "PAGE=file:///%HERE:\=/%index.html?%OPTS%"
set PROFILE=%LOCALAPPDATA%\SpaceSimPit\panel-profile

start "" "%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe" ^
  --user-data-dir="%PROFILE%" --no-first-run --kiosk "%PAGE%" --edge-kiosk-type=fullscreen ^
  --window-position=%PANEL_X%,%PANEL_Y% --disable-features=Translate --autoplay-policy=no-user-gesture-required
