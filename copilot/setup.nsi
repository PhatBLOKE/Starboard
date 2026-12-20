Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"

!define APP "SC Voice Copilot"
!define EXE "SC Voice Copilot.exe"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\SCVoiceCopilot"
!ifndef VER
  !define VER "0.1.0"
!endif
!ifndef SRC
  !define SRC "stage"
!endif
!ifndef OUT
  !define OUT "SC-Voice-Copilot-Setup.exe"
!endif
!ifndef KOFI
  !define KOFI "https://ko-fi.com/"
!endif

Name "${APP}"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\SC Voice Copilot"
InstallDirRegKey HKCU "${UNKEY}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText "${APP} ${VER}: free, unofficial, fan-made"
VIProductVersion "${VER}.0"
VIAddVersionKey "ProductName" "${APP}"
VIAddVersionKey "FileDescription" "${APP} installer"
VIAddVersionKey "FileVersion" "${VER}"
VIAddVersionKey "ProductVersion" "${VER}"
VIAddVersionKey "LegalCopyright" "MIT licence. Unofficial fan project, not made or endorsed by Cloud Imperium Games."

!define MUI_ICON "${SRC}/app/copilot.ico"
!define MUI_UNICON "${SRC}/app/copilot.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "SC Voice Copilot ${VER}"
!define MUI_WELCOMEPAGE_TEXT "A free voice copilot for Star Citizen. You talk, it answers out loud and does what you ask in the game.$\r$\n$\r$\nFree two ways: run the AI on your own spare Linux PC, or use a free API key. No subscription, ever.$\r$\n$\r$\nThe next page explains exactly what it does, why, and what happens to your data, before anything is installed.$\r$\n$\r$\nUnofficial and fan-made: not made or endorsed by Cloud Imperium Games."
!define MUI_FINISHPAGE_TITLE "Ready for take-off"
!define MUI_FINISHPAGE_TEXT "SC Voice Copilot is installed. It lives by the clock in the system tray, and opens Setup the first time it starts.$\r$\n$\r$\nIt's free. If it helps you, you can buy the author a coffee on Ko-fi ♥"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Start SC Voice Copilot"
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\README.html"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Open the read me (how to set it up)"
!define MUI_FINISHPAGE_LINK "Support it on Ko-fi"
!define MUI_FINISHPAGE_LINK_LOCATION "${KOFI}"

!insertmacro MUI_PAGE_WELCOME
!define MUI_PAGE_HEADER_TEXT "What it does and why"
!define MUI_PAGE_HEADER_SUBTEXT "Please read this before installing."
!define MUI_LICENSEPAGE_TEXT_TOP "What it does, why, how it uses your data, and its limits."
!define MUI_LICENSEPAGE_TEXT_BOTTOM "Nothing has been installed yet."
!define MUI_LICENSEPAGE_BUTTON "I understand >"
!insertmacro MUI_PAGE_LICENSE "${SRC}/app/BEFORE-YOU-INSTALL.txt"
!insertmacro MUI_PAGE_LICENSE "${SRC}/app/LICENSE"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

!macro CloseCopilot
  ; close the running copilot (and anything it started) and wait until it has really gone, so files aren't locked
  nsExec::Exec 'taskkill /IM "${EXE}" /T /F'
  StrCpy $R9 0
  ${Do}
    nsExec::ExecToStack 'cmd /c tasklist /FI "IMAGENAME eq ${EXE}" /NH | find /I "${EXE}"'
    Pop $R8
    Pop $R7
    ${If} $R8 != 0
      ${Break}
    ${EndIf}
    nsExec::Exec 'taskkill /IM "${EXE}" /T /F'
    Sleep 250
    IntOp $R9 $R9 + 1
  ${LoopUntil} $R9 >= 40
  Sleep 300
!macroend

Function .onInit
  !insertmacro CloseCopilot
FunctionEnd

Section "SC Voice Copilot (required)" SecMain
  SectionIn RO
  SetOutPath "$INSTDIR"
  SetOverwrite on
  File /r "${SRC}/app/*.*"
  SetOutPath "$INSTDIR\AI box (Linux)"
  File /r "${SRC}/aibox/*.*"
  SetOutPath "$INSTDIR"

  CreateDirectory "$SMPROGRAMS\${APP}"
  CreateShortcut "$SMPROGRAMS\${APP}\${APP}.lnk" "$INSTDIR\${EXE}"
  CreateShortcut "$SMPROGRAMS\${APP}\Read me.lnk" "$INSTDIR\README.html"
  CreateShortcut "$SMPROGRAMS\${APP}\AI box files (Linux).lnk" "$INSTDIR\AI box (Linux)"
  WriteINIStr "$SMPROGRAMS\${APP}\Support it on Ko-fi.url" "InternetShortcut" "URL" "${KOFI}"
  CreateShortcut "$SMPROGRAMS\${APP}\Uninstall.lnk" "$INSTDIR\Uninstall.exe"

  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${UNKEY}" "Publisher" "PhatBLOKE (fan-made)"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\${EXE}"
  WriteRegStr HKCU "${UNKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "URLInfoAbout" "${KOFI}"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
SectionEnd

Section "Desktop shortcut" SecDesk
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${EXE}"
SectionEnd

Section /o "Start with Windows" SecRun
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}" '"$INSTDIR\${EXE}"'
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecMain} "The copilot app, its read me, and the AI box script for a spare Linux PC."
  !insertmacro MUI_DESCRIPTION_TEXT ${SecDesk} "A shortcut on the desktop."
  !insertmacro MUI_DESCRIPTION_TEXT ${SecRun} "Start the copilot in the tray when Windows starts."
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  !insertmacro CloseCopilot
  RMDir /r "$INSTDIR"
  RMDir /r "$SMPROGRAMS\${APP}"
  Delete "$DESKTOP\${APP}.lnk"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP}"
  DeleteRegKey HKCU "${UNKEY}"
  MessageBox MB_YESNO "Also delete your settings, instant commands and downloaded speech models?$\r$\n($LOCALAPPDATA\SCVoiceCopilot)" /SD IDNO IDNO +2
  RMDir /r "$LOCALAPPDATA\SCVoiceCopilot"
SectionEnd
