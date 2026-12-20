Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
Var VCDIR

!define APP "Starboard"
!define VER "1.4.6"
!define EXE "Starboard.exe"
!define MIDEXE "Star Citizen Telemetry App.exe"
!define MIDKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\StarCitizenTelemetryApp"
!define MIDAPP "Star Citizen Telemetry App"
!define OLDEXE "SpaceSimPit Panel.exe"
!define OLDKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\SpaceSimPitPanel"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Starboard"
!define WV2 "Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
!ifndef SRC
  !define SRC "files"
!endif
!ifndef OUT
  !define OUT "Starboard-Setup.exe"
!endif

Name "${APP}"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\Starboard"
InstallDirRegKey HKCU "${UNKEY}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText "${APP} ${VER}"
VIProductVersion "${VER}.0"
VIAddVersionKey "ProductName" "${APP}"
VIAddVersionKey "FileDescription" "${APP} installer"
VIAddVersionKey "FileVersion" "${VER}"
VIAddVersionKey "ProductVersion" "${VER}"
VIAddVersionKey "LegalCopyright" "MIT licence. Unofficial fan project, not made or endorsed by Cloud Imperium Games."

!define MUI_ICON "${SRC}/panel.ico"
!define MUI_UNICON "${SRC}/panel.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TEXT "This installs Starboard, an unofficial telemetry dashboard for Star Citizen. It is a fan-made tool (not made or endorsed by Cloud Imperium Games). It shows a full-screen status panel on a second screen from the game's own telemetry, with a tablet touch panel, layout editor, gauges, voice callouts and alerts.$\r$\n$\r$\nIt runs as its own app from the system tray, not in a browser. It installs for you only and doesn't need admin rights. Your layouts, voice settings and recordings are kept if you reinstall."
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Start it now"
!define MUI_FINISHPAGE_SHOWREADME ""
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Start with Windows"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION AutoStart

!insertmacro MUI_PAGE_WELCOME
!define MUI_LICENSEPAGE_TEXT_TOP "What this tool does, its limits and how it uses data."
!define MUI_LICENSEPAGE_BUTTON "Next >"
!insertmacro MUI_PAGE_LICENSE "${SRC}/ABOUT.txt"
!insertmacro MUI_PAGE_LICENSE "${SRC}/LICENSE"
!insertmacro MUI_PAGE_DIRECTORY
!define MUI_PAGE_HEADER_TEXT "Choose what to install"
!define MUI_PAGE_HEADER_SUBTEXT "Tick Voice Copilot here if you want to talk to your ship."
!define MUI_COMPONENTSPAGE_TEXT_TOP "Starboard is always installed. Tick Voice Copilot (optional) to add the free voice copilot as well; you can also install it later by running this installer again."
!insertmacro MUI_PAGE_COMPONENTS
!define MUI_PAGE_HEADER_TEXT "Voice Copilot: what it does and why"
!define MUI_PAGE_HEADER_SUBTEXT "Only shown because you ticked Voice Copilot. Nothing has been installed yet."
!define MUI_LICENSEPAGE_TEXT_TOP "What the optional voice copilot does, how it uses your data, and its limits."
!define MUI_LICENSEPAGE_BUTTON "I understand >"
!define MUI_PAGE_CUSTOMFUNCTION_PRE SkipCopilotPage
!insertmacro MUI_PAGE_LICENSE "${SRC}/COPILOT-ABOUT.txt"
!define MUI_PAGE_HEADER_TEXT "Voice Copilot: where to install it"
!define MUI_PAGE_HEADER_SUBTEXT "It installs as its own app, so it gets its own folder."
!define MUI_DIRECTORYPAGE_TEXT_TOP "Pick a folder for SC Voice Copilot. Any folder you can write to works, such as one on another drive. Program Files needs admin rights, so avoid it."
!define MUI_DIRECTORYPAGE_TEXT_DESTINATION "Voice Copilot folder"
!define MUI_DIRECTORYPAGE_VARIABLE $VCDIR
!define MUI_PAGE_CUSTOMFUNCTION_PRE CopilotDirPre
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function AutoStart
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}" '"$INSTDIR\${EXE}"'
FunctionEnd

!define WV2URL "https://go.microsoft.com/fwlink/p/?LinkId=2124703"
Var WV2

; WebView2 (the web engine the app draws with) is in Windows 11 and up-to-date Windows 10, but not always
Function FindWebView2
  StrCpy $WV2 ""
  SetRegView 64
  ReadRegStr $WV2 HKLM "SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}" "pv"
  SetRegView 32
  ${If} $WV2 == ""
  ${OrIf} $WV2 == "0.0.0.0"
    ReadRegStr $WV2 HKLM "SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}" "pv"
  ${EndIf}
  ${If} $WV2 == ""
  ${OrIf} $WV2 == "0.0.0.0"
    ReadRegStr $WV2 HKCU "${WV2}" "pv"
  ${EndIf}
  ${If} $WV2 == ""
  ${OrIf} $WV2 == "0.0.0.0"
    SetRegView 64
    ReadRegStr $WV2 HKCU "${WV2}" "pv"
    SetRegView 32
  ${EndIf}
  ${If} $WV2 == "0.0.0.0"
    StrCpy $WV2 ""
  ${EndIf}
  ; last resort: the runtime's own folder (machine-wide or per-user install)
  ${If} $WV2 == ""
    ${If} ${FileExists} "$PROGRAMFILES32\Microsoft\EdgeWebView\Application\*.*"
    ${OrIf} ${FileExists} "$LOCALAPPDATA\Microsoft\EdgeWebView\Application\*.*"
      StrCpy $WV2 "found"
    ${EndIf}
  ${EndIf}
FunctionEnd

Function .onInit
  InitPluginsDir
  nsExec::Exec 'taskkill /IM "${EXE}" /T /F'
  nsExec::Exec 'taskkill /IM "${OLDEXE}" /T /F'
  nsExec::Exec 'taskkill /IM "${MIDEXE}" /T /F'
FunctionEnd

Section "-WebView2"
  Call FindWebView2
  ${If} $WV2 == ""
    DetailPrint "Downloading the Microsoft WebView2 Runtime (about 2 MB, then it fetches the rest)..."
    Delete "$TEMP\MicrosoftEdgeWebview2Setup.exe"
    nsExec::ExecToLog '"$SYSDIR\curl.exe" -sSL --retry 2 -o "$TEMP\MicrosoftEdgeWebview2Setup.exe" "${WV2URL}"'
    ${IfNot} ${FileExists} "$TEMP\MicrosoftEdgeWebview2Setup.exe"
      nsExec::ExecToLog `powershell -NoProfile -ExecutionPolicy Bypass -Command "$$ProgressPreference='SilentlyContinue'; Invoke-WebRequest -UseBasicParsing -Uri '${WV2URL}' -OutFile '$TEMP\MicrosoftEdgeWebview2Setup.exe'"`
    ${EndIf}
    ${If} ${FileExists} "$TEMP\MicrosoftEdgeWebview2Setup.exe"
      DetailPrint "Installing the WebView2 Runtime..."
      ExecWait '"$TEMP\MicrosoftEdgeWebview2Setup.exe" /silent /install' $0
      Delete "$TEMP\MicrosoftEdgeWebview2Setup.exe"
      Call FindWebView2
    ${EndIf}
    ${If} $WV2 == ""
      MessageBox MB_ICONEXCLAMATION|MB_YESNO "The Microsoft WebView2 Runtime couldn't be installed automatically (no internet?). The app needs it to draw the panel.$\r$\n$\r$\nOpen its download page? Pick 'Evergreen Bootstrapper'." /SD IDNO IDNO +2
      ExecShell "open" "https://developer.microsoft.com/microsoft-edge/webview2/"
    ${Else}
      DetailPrint "WebView2 Runtime $WV2 installed."
    ${EndIf}
  ${Else}
    DetailPrint "WebView2 Runtime $WV2 found."
  ${EndIf}
SectionEnd

Section "Panel app (required)" SecMain
  SectionIn RO
  SetOutPath "$INSTDIR"
  SetOverwrite on
  File "${SRC}/${EXE}"
  File "${SRC}/README.md"
  File "${SRC}/LICENSE"
  File "${SRC}/LICENSE-RSI.txt"
  File "${SRC}/ABOUT.txt"
  File "${SRC}/panel.ico"
  SetOutPath "$INSTDIR\web"
  File "${SRC}/web/index.html"
  File "${SRC}/web/config.example.js"
  SetOutPath "$INSTDIR\web\voices"
  File "${SRC}/web/voices/README.txt"
  SetOutPath "$INSTDIR"
  ; keep settings from the earlier browser-launcher version, then tidy it up
  ${If} ${FileExists} "$INSTDIR\config.js"
  ${AndIfNot} ${FileExists} "$INSTDIR\web\config.js"
    Rename "$INSTDIR\config.js" "$INSTDIR\web\config.js"
  ${EndIf}
  IfFileExists "$INSTDIR\web\config.js" +2
  CopyFiles /SILENT "$INSTDIR\web\config.example.js" "$INSTDIR\web\config.js"
  Delete "$INSTDIR\index.html"
  Delete "$INSTDIR\config.example.js"
  Delete "$INSTDIR\Start pen panel.bat"
  Delete "$INSTDIR\Edit layout.bat"
  Delete "$INSTDIR\Replay a session.bat"
  Delete "$INSTDIR\voices\README.txt"
  RMDir "$INSTDIR\voices"

  ; the app used to be called SpaceSimPit Panel: carry its config.js over, then remove it (layouts and settings live in %LOCALAPPDATA%\SpaceSimPit and stay)
  ReadRegStr $0 HKCU "${OLDKEY}" "InstallLocation"
  ${If} $0 != ""
  ${AndIf} $0 != $INSTDIR
    ${If} ${FileExists} "$0\web\config.js"
      CopyFiles /SILENT "$0\web\config.js" "$INSTDIR\web\config.js"
    ${EndIf}
    ${If} ${FileExists} "$0\web\voices\*.*"
      CopyFiles /SILENT "$0\web\voices\*.*" "$INSTDIR\web\voices"
    ${EndIf}
    ; remove the old program files by hand (not its uninstaller, which would offer to delete your settings)
    Delete "$0\${OLDEXE}"
    Delete "$0\README.md"
    Delete "$0\LICENSE"
    Delete "$0\panel.ico"
    Delete "$0\Uninstall.exe"
    Delete "$0\web\index.html"
    Delete "$0\web\config.example.js"
    Delete "$0\web\config.js"
    Delete "$0\web\voices\README.txt"
    RMDir "$0\web\voices"
    RMDir "$0\web"
    RMDir "$0"
  ${EndIf}
  DeleteRegKey HKCU "${OLDKEY}"
  ; and then Star Citizen Telemetry App (v1.2.0 to 1.2.3)
  ReadRegStr $0 HKCU "${MIDKEY}" "InstallLocation"
  ${If} $0 != ""
  ${AndIf} $0 != $INSTDIR
    ${If} ${FileExists} "$0\web\config.js"
      CopyFiles /SILENT "$0\web\config.js" "$INSTDIR\web\config.js"
    ${EndIf}
    ${If} ${FileExists} "$0\web\voices\*.*"
      CopyFiles /SILENT "$0\web\voices\*.*" "$INSTDIR\web\voices"
    ${EndIf}
    Delete "$0\${MIDEXE}"
    Delete "$0\README.md"
    Delete "$0\LICENSE"
    Delete "$0\LICENSE-RSI.txt"
    Delete "$0\ABOUT.txt"
    Delete "$0\panel.ico"
    Delete "$0\Uninstall.exe"
    Delete "$0\web\index.html"
    Delete "$0\web\config.example.js"
    Delete "$0\web\config.js"
    Delete "$0\web\voices\README.txt"
    RMDir "$0\web\voices"
    RMDir "$0\web"
    RMDir "$0"
  ${EndIf}
  DeleteRegKey HKCU "${MIDKEY}"
  RMDir /r "$SMPROGRAMS\${MIDAPP}"
  Delete "$DESKTOP\${MIDAPP}.lnk"
  ReadRegStr $1 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${MIDAPP}"
  ${If} $1 != ""
    DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${MIDAPP}"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}" '"$INSTDIR\${EXE}"'
  ${EndIf}
  RMDir /r "$SMPROGRAMS\SpaceSimPit Panel"
  Delete "$DESKTOP\SpaceSimPit Panel.lnk"
  ReadRegStr $1 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "SpaceSimPit Panel"
  ${If} $1 != ""
    DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "SpaceSimPit Panel"
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}" '"$INSTDIR\${EXE}"'
  ${EndIf}

  RMDir /r "$SMPROGRAMS\${APP}"
  CreateDirectory "$SMPROGRAMS\${APP}"
  CreateShortCut "$SMPROGRAMS\${APP}\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "Show the telemetry panel"
  CreateShortCut "$SMPROGRAMS\${APP}\Settings.lnk" "$INSTDIR\${EXE}" "--setup" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "Look, game link, voice, alerts, tablet, keys"
  CreateShortCut "$SMPROGRAMS\${APP}\Edit layout.lnk" "$INSTDIR\${EXE}" "--edit" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "Move and resize panels and gauges"
  CreateShortCut "$SMPROGRAMS\${APP}\Replay a session.lnk" "$INSTDIR\${EXE}" "--replay" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "Replay recorded flights"
  CreateShortCut "$SMPROGRAMS\${APP}\Settings folder.lnk" "$INSTDIR\web"
  CreateShortCut "$SMPROGRAMS\${APP}\Uninstall.lnk" "$INSTDIR\Uninstall.exe"

  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${UNKEY}" "Publisher" "PhatBLOKE (unofficial fan project)"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\${EXE}"
  WriteRegStr HKCU "${UNKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
SectionEnd

Section /o "Voice Copilot (optional)" SecVC
  SetOutPath "$PLUGINSDIR"
  File "${SRC}/SC-Voice-Copilot-Setup.exe"
  DetailPrint "Installing SC Voice Copilot..."
  DetailPrint "Folder: $VCDIR"
  ExecWait '"$PLUGINSDIR\SC-Voice-Copilot-Setup.exe" /S /D=$VCDIR' $0
  Delete "$PLUGINSDIR\SC-Voice-Copilot-Setup.exe"
  ${If} $0 == 0
    DetailPrint "SC Voice Copilot installed. It is in the Start menu, with the AI box (Linux) files beside it."
  ${Else}
    DetailPrint "SC Voice Copilot setup ended with code $0."
  ${EndIf}
  SetOutPath "$INSTDIR"
SectionEnd

Section "Desktop shortcut" SecDesk
  Delete "$DESKTOP\Start pen panel.lnk"
  CreateShortCut "$DESKTOP\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "Show the telemetry panel"
SectionEnd

Function SkipCopilotPage
  ${IfNot} ${SectionIsSelected} ${SecVC}
    Abort
  ${EndIf}
FunctionEnd

Function CopilotDirPre
  ${IfNot} ${SectionIsSelected} ${SecVC}
    Abort
  ${EndIf}
  ${If} $VCDIR == ""
    ReadRegStr $VCDIR HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\SCVoiceCopilot" "InstallLocation"
  ${EndIf}
  ${If} $VCDIR == ""
    ${GetParent} "$INSTDIR" $0
    StrCpy $VCDIR "$0\SC Voice Copilot"
  ${EndIf}
FunctionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecMain} "The panel app, the layout and voice editor, replay, and Start menu shortcuts."
  !insertmacro MUI_DESCRIPTION_TEXT ${SecDesk} "A desktop shortcut."
  !insertmacro MUI_DESCRIPTION_TEXT ${SecVC} "Optional. A free voice copilot: you talk, it answers and does what you ask. Installs as its own app with its own uninstaller. The AI can run on a spare Linux PC (scripts included) or use a free API key."
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Function un.onInit
  nsExec::Exec 'taskkill /IM "${EXE}" /T /F'
  nsExec::Exec 'taskkill /IM "${OLDEXE}" /T /F'
FunctionEnd

Section "Uninstall"
  Delete "$INSTDIR\${EXE}"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\LICENSE-RSI.txt"
  Delete "$INSTDIR\ABOUT.txt"
  Delete "$INSTDIR\panel.ico"
  Delete "$INSTDIR\web\index.html"
  Delete "$INSTDIR\web\config.example.js"
  Delete "$INSTDIR\web\voices\README.txt"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$DESKTOP\${APP}.lnk"
  RMDir /r "$SMPROGRAMS\${APP}"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}"
  DeleteRegKey HKCU "${UNKEY}"
  MessageBox MB_YESNO|MB_DEFBUTTON2 "Also delete your settings (config.js), sound packs, saved layouts, voice settings and flight recordings?" /SD IDNO IDNO keep
    RMDir /r "$INSTDIR\web"
    RMDir /r "$LOCALAPPDATA\SpaceSimPit"
  keep:
  RMDir "$INSTDIR\web\voices"
  RMDir "$INSTDIR\web"
  RMDir "$INSTDIR"
SectionEnd
