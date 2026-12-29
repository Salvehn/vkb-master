Unicode True
RequestExecutionLevel user
ManifestDPIAware True
ManifestSupportedOS all
SetCompressor /SOLID lzma
CRCCheck force

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!include "x64.nsh"
!include "Win\COM.nsh"

!define NAME "T-Rudder Control"
!define EXE "TRudderControl.exe"
!define HOME "$LOCALAPPDATA\Programs\TRudderControl"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\TRudderControl"
!define SITE "https://github.com/Salvehn/t-rudder-control"

Name "${NAME}"
OutFile "${SETUP_FILE}"
InstallDir "${HOME}"
VIProductVersion "${APP_VERSION}.0"
VIAddVersionKey "ProductName" "${NAME}"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "FileDescription" "${NAME} x64 Setup"
VIAddVersionKey "LegalCopyright" "Salvehn"

!ifdef APP_ICON
    !define MUI_ICON "${APP_ICON}"
    !define MUI_UNICON "${APP_ICON}"
!endif
!define MUI_ABORTWARNING
!define MUI_COMPONENTSPAGE_TEXT_TOP "Установка ${NAME} ${APP_VERSION} для текущего пользователя.$\r$\nДрайвер vJoy устанавливается отдельно по вашему выбору в приложении."
!define MUI_COMPONENTSPAGE_NODESC
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_UNCONFIRMPAGE_TEXT_TOP "Удалить ${NAME} с этого компьютера? Профили, калибровка и драйвер vJoy сохранятся."
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Russian"

Var Updating
Var Staged
Var StagedUninstaller
Var MoveFlags

!macro Fail message
    MessageBox MB_OK|MB_ICONSTOP "${message}" /SD IDOK
    SetErrorLevel 1
    Abort
!macroend

!macro Initialize
    ${IfNot} ${RunningX64}
        !insertmacro Fail "Требуется 64-разрядная версия Windows."
    ${EndIf}
    SetShellVarContext current
    SetRegView 64
    ; Never take an installation or removal path from /D, _? or the registry.
    StrCpy $INSTDIR "${HOME}"
    System::Call 'kernel32::CreateMutexW(p 0, i 0, w "Local\TRudderControl.Setup") p.r0 ?e'
    Pop $1
    ${If} $0 == 0
    ${OrIf} $1 == 183
        !insertmacro Fail "Другая установка уже запущена."
    ${EndIf}
!macroend

Function .onInit
    !insertmacro Initialize
    StrCpy $Updating 0
    ${GetParameters} $R0
    ${GetOptions} $R0 "/UPDATE" $0
    ${IfNot} ${Errors}
    ${AndIf} $0 == ""
        StrCpy $Updating 1
    ${EndIf}
    ReadRegStr $0 HKCU "${UNKEY}" "InstallLocation"
    ; MOVEFILE_WRITE_THROUGH. Allow replacement only for a registered copy.
    StrCpy $MoveFlags 9
    ${If} $0 != "$INSTDIR"
        StrCpy $MoveFlags 8
        ${If} $Updating == 1
            !insertmacro Fail "Не найдена установленная копия ${NAME}."
        ${EndIf}
        ${If} $0 != ""
        ${OrIf} ${FileExists} "$INSTDIR\${EXE}"
        ${OrIf} ${FileExists} "$INSTDIR\Uninstall.exe"
            !insertmacro Fail "Папка или запись установки занята. Существующие файлы сохранены."
        ${EndIf}
    ${EndIf}
    ; Synchronize only. No process is ever terminated or modified.
    ${GetOptions} $R0 "/PID=" $0
    ${IfNot} ${Errors}
        IntFmt $1 "%u" $0
        ${If} $0 != $1
        ${OrIf} $1 == "0"
            !insertmacro Fail "Неверный номер процесса."
        ${EndIf}
        System::Call 'kernel32::OpenProcess(i 0x00100000, i 0, i r0) p.r1 ?e'
        Pop $2
        ${If} $1 != 0
            System::Call 'kernel32::WaitForSingleObject(p r1, i 30000) i.r2'
            System::Call 'kernel32::CloseHandle(p r1)'
            ${If} $2 != 0
                !insertmacro Fail "Закройте ${NAME} и повторите установку."
            ${EndIf}
        ${ElseIf} $2 != 87
            ; ERROR_INVALID_PARAMETER (87) means this PID has already exited.
            !insertmacro Fail "Не удалось дождаться закрытия ${NAME}."
        ${EndIf}
    ${EndIf}
    ClearErrors
FunctionEnd

; Keep any pre-existing shortcut, including desktop links the user replaced.
!macro AddLink where marker
    ${IfNot} ${FileExists} "${where}\${NAME}.lnk"
        ClearErrors
        CreateShortcut "${where}\${NAME}.lnk" "$INSTDIR\${EXE}"
        ${IfNot} ${Errors}
            WriteRegDWORD HKCU "${UNKEY}" "${marker}" 1
        ${EndIf}
    ${EndIf}
!macroend

Section "${NAME} и ярлык в меню «Пуск»" Main
    SectionIn RO
    InitPluginsDir
    SetOutPath "$PLUGINSDIR"
    File "/oname=${EXE}" "${APP_FILE}"
    ClearErrors
    SetOutPath "$INSTDIR"
    IfErrors failed
    ; Stage on the destination volume. Never truncate a running app or replace
    ; it with a partially extracted image if disk space runs out.
    ClearErrors
    GetTempFileName $Staged "$INSTDIR"
    IfErrors failed
    GetTempFileName $StagedUninstaller "$INSTDIR"
    IfErrors removeAppStage
    System::Call 'kernel32::CopyFileW(w "$PLUGINSDIR\${EXE}", w "$Staged", i 0) i.r0'
    StrCmp $0 0 removeBothStages
    WriteUninstaller "$StagedUninstaller"
    IfErrors removeBothStages
    System::Call 'kernel32::MoveFileExW(w "$StagedUninstaller", w "$INSTDIR\Uninstall.exe", i $MoveFlags) i.r0'
    StrCmp $0 0 removeBothStages
    System::Call 'kernel32::MoveFileExW(w "$Staged", w "$INSTDIR\${EXE}", i $MoveFlags) i.r0'
    ${If} $0 == 0
        ${If} $MoveFlags == 8
            Delete "$INSTDIR\Uninstall.exe"
        ${EndIf}
        Goto removeAppStage
    ${EndIf}

    ClearErrors
    WriteRegStr HKCU "${UNKEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${UNKEY}" "DisplayName" "${NAME}"
    WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${APP_VERSION}"
    WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\${EXE}"
    WriteRegStr HKCU "${UNKEY}" "Publisher" "Salvehn"
    WriteRegStr HKCU "${UNKEY}" "URLInfoAbout" "${SITE}"
    WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegStr HKCU "${UNKEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
    WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
    WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
    ${If} ${Errors}
        !insertmacro Fail "Не удалось зарегистрировать ${NAME} в Windows."
    ${EndIf}
    !insertmacro AddLink "$SMPROGRAMS" "StartMenuShortcut"
    Goto done

    removeBothStages:
    Delete "$StagedUninstaller"
    removeAppStage:
    Delete "$Staged"
    failed:
    !insertmacro Fail "Закройте ${NAME}, проверьте свободное место и повторите установку."
    done:
SectionEnd

Section /o "Ярлык на рабочем столе" Desktop
    !insertmacro AddLink "$DESKTOP" "DesktopShortcut"
SectionEnd

Section -Restart
    ${If} $Updating == 1
        ClearErrors
        Exec '"$INSTDIR\${EXE}"'
        ${If} ${Errors}
            !insertmacro Fail "Обновление установлено. Запустите ${NAME} из меню «Пуск»."
        ${EndIf}
    ${EndIf}
SectionEnd

Function un.onInit
    !insertmacro Initialize
    ReadRegStr $0 HKCU "${UNKEY}" "InstallLocation"
    ${If} $0 != "$INSTDIR"
        !insertmacro Fail "Не найдена зарегистрированная копия ${NAME}."
    ${EndIf}
FunctionEnd

; Remove only links created by this installation that still point at its EXE.
!macro RemoveLink where marker
    ReadRegDWORD $0 HKCU "${UNKEY}" "${marker}"
    ${If} $0 == 1
    ${AndIf} ${FileExists} "${where}\${NAME}.lnk"
        !insertmacro ComHlpr_CreateInProcInstance ${CLSID_ShellLink} ${IID_IShellLink} r0 ""
        ${If} $0 P<> 0
            ${IUnknown::QueryInterface} $0 '("${IID_IPersistFile}",.r1)'
            ${If} $1 P<> 0
                ${IPersistFile::Load} $1 '("${where}\${NAME}.lnk",0).r2'
                ${If} $2 == 0
                    ${IShellLink::GetPath} $0 '(.r3,${NSIS_MAX_STRLEN},0,0).r2'
                    ${If} $2 == 0
                    ${AndIf} $3 == "$INSTDIR\${EXE}"
                        Delete "${where}\${NAME}.lnk"
                    ${EndIf}
                ${EndIf}
                ${IUnknown::Release} $1 ""
            ${EndIf}
            ${IUnknown::Release} $0 ""
        ${EndIf}
    ${EndIf}
!macroend

Section "Uninstall"
    SetOutPath "$TEMP"
    ClearErrors
    Delete "$INSTDIR\${EXE}"
    ${If} ${Errors}
        !insertmacro Fail "Закройте ${NAME} и повторите удаление."
    ${EndIf}
    !insertmacro RemoveLink "$SMPROGRAMS" "StartMenuShortcut"
    !insertmacro RemoveLink "$DESKTOP" "DesktopShortcut"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
    DeleteRegKey HKCU "${UNKEY}"
SectionEnd
