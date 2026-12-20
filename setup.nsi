Unicode true
RequestExecutionLevel user
Name "Frocko 0.18.0"
OutFile "@OUTPUT@"
Icon "frog.ico"
UninstallIcon "frog.ico"
SetCompressor zlib
!include MUI2.nsh
!include x64.nsh
!ifdef LAB
!define ROOT "@LAB@\App"
!define MENU "@LAB@\Menu"
!define DESK "@LAB@\Desktop"
!else
!define ROOT "$LOCALAPPDATA\Programs\Frocko"
!define MENU "$SMPROGRAMS\Frocko"
!define DESK "$DESKTOP"
!endif
!define CLIENT "Software\Clients\StartMenuInternet\Frocko"
!define ARP "Software\Microsoft\Windows\CurrentVersion\Uninstall\Frocko"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE English
Function .onInit
 SetRegView 64
 ${IfNot} ${RunningX64}
 Abort
 ${EndIf}
 StrCpy $INSTDIR "${ROOT}"
FunctionEnd
Section "Frocko" 
 SectionIn RO
 IfFileExists "$INSTDIR\Frocko.exe" 0 fresh
 InitPluginsDir
 SetOutPath "$PLUGINSDIR"
 File "@HELPER@"
 ExecWait '"$PLUGINSDIR\Upgrade.exe" "$INSTDIR"' $0
 StrCmp $0 "0" fresh
 MessageBox MB_OK "Close Frocko and check that this is a supported version and enough disk space is available." /SD IDOK
 Abort
 fresh:
@FILES@
 WriteUninstaller "$INSTDIR\Uninstall.exe"
 SetOutPath "$INSTDIR"
 CreateDirectory "${MENU}"
 CreateShortcut "${MENU}\Frocko.lnk" "$INSTDIR\Frocko.exe"
 CreateShortcut "${MENU}\Verify Frocko update.lnk" "$INSTDIR\Frocko.exe" "--verify"
 CreateShortcut "${MENU}\About Frocko.lnk" "$INSTDIR\Frocko.exe" "--about"
 CreateShortcut "${MENU}\Recover Frocko.lnk" "$INSTDIR\Frocko.exe" "--recover"
!ifndef LAB
 WriteRegStr HKCU "${ARP}" "DisplayName" "Frocko"
 WriteRegStr HKCU "${ARP}" "DisplayVersion" "0.18.0"
 WriteRegStr HKCU "${ARP}" "DisplayIcon" "$INSTDIR\Frocko.exe"
 WriteRegStr HKCU "${ARP}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
 WriteRegStr HKCU "${CLIENT}" "" "Frocko"
 WriteRegStr HKCU "${CLIENT}\shell\open\command" "" '"$INSTDIR\Frocko.exe"'
 WriteRegStr HKCU "${CLIENT}\Capabilities" "ApplicationName" "Frocko"
 WriteRegStr HKCU "${CLIENT}\Capabilities" "ApplicationDescription" "Frocko web browser"
 WriteRegStr HKCU "${CLIENT}\Capabilities\URLAssociations" "http" "Frocko.URL"
 WriteRegStr HKCU "${CLIENT}\Capabilities\URLAssociations" "https" "Frocko.URL"
 WriteRegStr HKCU "Software\Classes\Frocko.URL" "" "Frocko web link"
 WriteRegStr HKCU "Software\Classes\Frocko.URL" "URL Protocol" ""
 WriteRegStr HKCU "Software\Classes\Frocko.URL\shell\open\command" "" '"$INSTDIR\Frocko.exe" --url "%1"'
 WriteRegStr HKCU "Software\RegisteredApplications" "Frocko" "${CLIENT}\Capabilities"
!endif
SectionEnd
Section "Desktop shortcut"
 CreateDirectory "${DESK}"
 IfFileExists "${DESK}\Frocko.lnk" done
 CreateShortcut "${DESK}\Frocko.lnk" "$INSTDIR\Frocko.exe"
 FileOpen $0 "$INSTDIR\desktop.marker" w
 FileClose $0
 done:
SectionEnd
Section "Uninstall"
 SetRegView 64
 StrCmp $INSTDIR "${ROOT}" +2
 Abort
 IfFileExists "$INSTDIR\runtime\profile\parent.lock" 0 closed
 Delete "$INSTDIR\runtime\profile\parent.lock"
 IfFileExists "$INSTDIR\runtime\profile\parent.lock" 0 closed
 MessageBox MB_OK "Close Frocko before uninstalling." /SD IDOK
 Abort
 closed:
 StrCpy $1 35
 retry:
 Delete "$INSTDIR\Frocko.exe"
 IfFileExists "$INSTDIR\Frocko.exe" 0 unlocked
 Sleep 1000
 IntOp $1 $1 - 1
 IntCmp $1 0 busy busy retry
 busy:
 MessageBox MB_OK "Frocko is still running. Close it and try again." /SD IDOK
 Abort
 unlocked:
!ifndef LAB
 DeleteRegValue HKCU "Software\RegisteredApplications" "Frocko"
 DeleteRegKey HKCU "${CLIENT}"
 DeleteRegKey HKCU "${ARP}"
 DeleteRegKey HKCU "Software\Classes\Frocko.URL"
!endif
 IfFileExists "$INSTDIR\desktop.marker" 0 +3
 Delete "${DESK}\Frocko.lnk"
 Delete "$INSTDIR\desktop.marker"
 Delete "${MENU}\Frocko.lnk"
 Delete "${MENU}\Verify Frocko update.lnk"
 Delete "${MENU}\About Frocko.lnk"
 Delete "${MENU}\Recover Frocko.lnk"
 RMDir "${MENU}"
@REMOVE@
 Delete "$INSTDIR\Uninstall.exe"
 RMDir "$INSTDIR"
SectionEnd
