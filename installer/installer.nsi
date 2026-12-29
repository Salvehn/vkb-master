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

!define NAME "VKB Master"
!define LEGACY "T-Rudder Control"
!define EXE "TRudderControl.exe"
!define HOME "$LOCALAPPDATA\Programs\TRudderControl"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\TRudderControl"
!define SITE "https://github.com/Salvehn/vkb-master"

Name "${NAME}"
OutFile "${SETUP_FILE}"
InstallDir "${HOME}"
VIProductVersion "${APP_VERSION}.0"

!ifdef APP_ICON
    !define MUI_ICON "${APP_ICON}"
    !define MUI_UNICON "${APP_ICON}"
!endif
!define MUI_ABORTWARNING
!define MUI_COMPONENTSPAGE_TEXT_TOP "$(InstallIntro)"
!define MUI_COMPONENTSPAGE_NODESC
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_UNCONFIRMPAGE_TEXT_TOP "$(RemoveIntro)"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
; NSIS matches the user's Windows UI language and falls back to the first
; language below. No language picker or saved preference is needed.
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Russian"

!macro VersionInfo lang description
    VIAddVersionKey /LANG=${lang} "ProductName" "${NAME}"
    VIAddVersionKey /LANG=${lang} "ProductVersion" "${APP_VERSION}"
    VIAddVersionKey /LANG=${lang} "FileVersion" "${APP_VERSION}"
    VIAddVersionKey /LANG=${lang} "FileDescription" "${description}"
    VIAddVersionKey /LANG=${lang} "LegalCopyright" "Salvehn"
!macroend
!insertmacro VersionInfo ${LANG_ENGLISH} "${NAME} x64 Setup"
!insertmacro VersionInfo ${LANG_RUSSIAN} "Установка ${NAME} x64"

LangString InstallIntro ${LANG_ENGLISH} "Install ${NAME} ${APP_VERSION} for the current user.$\r$\nYou can install the optional vJoy driver later in the app."
LangString InstallIntro ${LANG_RUSSIAN} "Установка ${NAME} ${APP_VERSION} для текущего пользователя.$\r$\nДрайвер vJoy устанавливается отдельно по вашему выбору в приложении."
LangString RemoveIntro ${LANG_ENGLISH} "Remove ${NAME} from this computer? Your profiles, calibration and vJoy driver will be kept."
LangString RemoveIntro ${LANG_RUSSIAN} "Удалить ${NAME} с этого компьютера? Профили, калибровка и драйвер vJoy сохранятся."
LangString MainComponent ${LANG_ENGLISH} "${NAME} and Start menu shortcut"
LangString MainComponent ${LANG_RUSSIAN} "${NAME} и ярлык в меню «Пуск»"
LangString DesktopComponent ${LANG_ENGLISH} "Desktop shortcut"
LangString DesktopComponent ${LANG_RUSSIAN} "Ярлык на рабочем столе"

LangString RequiresX64 ${LANG_ENGLISH} "64-bit Windows is required."
LangString RequiresX64 ${LANG_RUSSIAN} "Требуется 64-разрядная версия Windows."
LangString AlreadyRunning ${LANG_ENGLISH} "Another setup is already running."
LangString AlreadyRunning ${LANG_RUSSIAN} "Другая установка уже запущена."
LangString MissingInstall ${LANG_ENGLISH} "No installation of ${NAME} was found."
LangString MissingInstall ${LANG_RUSSIAN} "Не найдена установленная копия ${NAME}."
LangString InstallConflict ${LANG_ENGLISH} "The setup folder or registry entry is in use. Existing files are unchanged."
LangString InstallConflict ${LANG_RUSSIAN} "Папка или запись установки занята. Существующие файлы сохранены."
LangString InvalidPid ${LANG_ENGLISH} "Invalid process ID."
LangString InvalidPid ${LANG_RUSSIAN} "Неверный номер процесса."
LangString CloseForInstall ${LANG_ENGLISH} "Close ${NAME} and run setup again."
LangString CloseForInstall ${LANG_RUSSIAN} "Закройте ${NAME} и повторите установку."
LangString WaitFailed ${LANG_ENGLISH} "Could not wait for ${NAME} to close."
LangString WaitFailed ${LANG_RUSSIAN} "Не удалось дождаться закрытия ${NAME}."
LangString RegisterFailed ${LANG_ENGLISH} "Could not register ${NAME} with Windows."
LangString RegisterFailed ${LANG_RUSSIAN} "Не удалось зарегистрировать ${NAME} в Windows."
LangString InstallFailed ${LANG_ENGLISH} "Close ${NAME}, check the available disk space and run setup again."
LangString InstallFailed ${LANG_RUSSIAN} "Закройте ${NAME}, проверьте свободное место и повторите установку."
LangString RestartFailed ${LANG_ENGLISH} "Update installed. Open ${NAME} from the Start menu."
LangString RestartFailed ${LANG_RUSSIAN} "Обновление установлено. Запустите ${NAME} из меню «Пуск»."
LangString MissingRegistration ${LANG_ENGLISH} "No registered installation of ${NAME} was found."
LangString MissingRegistration ${LANG_RUSSIAN} "Не найдена зарегистрированная копия ${NAME}."
LangString CloseForRemoval ${LANG_ENGLISH} "Close ${NAME} and try uninstalling again."
LangString CloseForRemoval ${LANG_RUSSIAN} "Закройте ${NAME} и повторите удаление."

Var Updating
Var Staged
Var StagedUninstaller
Var MoveFlags
Var DesktopOptIn
Var MatchesApp
Var ExistingLink

!macro Fail message
    MessageBox MB_OK|MB_ICONSTOP "${message}" /SD IDOK
    SetErrorLevel 1
    Abort
!macroend

!macro Initialize
    ${IfNot} ${RunningX64}
        !insertmacro Fail "$(RequiresX64)"
    ${EndIf}
    SetShellVarContext current
    SetRegView 64
    ; Never take an installation or removal path from /D, _? or the registry.
    StrCpy $INSTDIR "${HOME}"
    System::Call 'kernel32::CreateMutexW(p 0, i 0, w "Local\TRudderControl.Setup") p.r0 ?e'
    Pop $1
    ${If} $0 == 0
    ${OrIf} $1 == 183
        !insertmacro Fail "$(AlreadyRunning)"
    ${EndIf}
!macroend

Function .onInit
    !insertmacro Initialize
    StrCpy $Updating 0
    StrCpy $DesktopOptIn 0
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
            !insertmacro Fail "$(MissingInstall)"
        ${EndIf}
        ${If} $0 != ""
        ${OrIf} ${FileExists} "$INSTDIR\${EXE}"
        ${OrIf} ${FileExists} "$INSTDIR\Uninstall.exe"
            !insertmacro Fail "$(InstallConflict)"
        ${EndIf}
    ${EndIf}
    ; Synchronize only. No process is ever terminated or modified.
    ${GetOptions} $R0 "/PID=" $0
    ${IfNot} ${Errors}
        IntFmt $1 "%u" $0
        ${If} $0 != $1
        ${OrIf} $1 == "0"
            !insertmacro Fail "$(InvalidPid)"
        ${EndIf}
        System::Call 'kernel32::OpenProcess(i 0x00100000, i 0, i r0) p.r1 ?e'
        Pop $2
        ${If} $1 != 0
            System::Call 'kernel32::WaitForSingleObject(p r1, i 30000) i.r2'
            System::Call 'kernel32::CloseHandle(p r1)'
            ${If} $2 != 0
                !insertmacro Fail "$(CloseForInstall)"
            ${EndIf}
        ${ElseIf} $2 != 87
            ; ERROR_INVALID_PARAMETER (87) means this PID has already exited.
            !insertmacro Fail "$(WaitFailed)"
        ${EndIf}
    ${EndIf}
    ClearErrors
FunctionEnd

; Read the saved target without launching the shortcut or resolving it interactively.
; A user-added argument also makes a shortcut distinct from the installed one.
!macro CheckLink path
    StrCpy $MatchesApp 0
    ${If} ${FileExists} "${path}"
        !insertmacro ComHlpr_CreateInProcInstance ${CLSID_ShellLink} ${IID_IShellLink} r0 ""
        ${If} $0 P<> 0
            ${IUnknown::QueryInterface} $0 '("${IID_IPersistFile}",.r1)'
            ${If} $1 P<> 0
                ${IPersistFile::Load} $1 '("${path}",0).r2'
                ${If} $2 == 0
                    ${IShellLink::GetPath} $0 '(.r3,${NSIS_MAX_STRLEN},0,0).r2'
                    ${If} $2 == 0
                    ${AndIf} $3 == "$INSTDIR\${EXE}"
                        ${IShellLink::GetArguments} $0 '(.r3,${NSIS_MAX_STRLEN}).r2'
                        ${If} $2 == 0
                        ${AndIf} $3 == ""
                            StrCpy $MatchesApp 1
                        ${EndIf}
                    ${EndIf}
                ${EndIf}
                ${IUnknown::Release} $1 ""
            ${EndIf}
            ${IUnknown::Release} $0 ""
        ${EndIf}
    ${EndIf}
!macroend

; The old and new names have independent ownership markers. Never transfer an
; old marker to a pre-existing VKB Master link, even when it opens this app.
!macro InstallLink where marker create
    StrCpy $ExistingLink 0
    ${If} $MoveFlags == 9
        !insertmacro CheckLink "${where}\${LEGACY}.lnk"
        ${If} $MatchesApp == 1
            StrCpy $ExistingLink 1
            ClearErrors
            ReadRegDWORD $0 HKCU "${UNKEY}" "${marker}"
            ${IfNot} ${Errors}
            ${AndIf} $0 == 1
                ${If} ${FileExists} "${where}\${NAME}.lnk"
                    !insertmacro CheckLink "${where}\${NAME}.lnk"
                    ${If} $MatchesApp == 1
                        Delete "${where}\${LEGACY}.lnk"
                    ${EndIf}
                ${Else}
                    ; MOVEFILE_WRITE_THROUGH only. Keep the old link if the rename fails.
                    System::Call 'kernel32::MoveFileExW(w "${where}\${LEGACY}.lnk", w "${where}\${NAME}.lnk", i 8) i.r0'
                    ${If} $0 != 0
                        WriteRegDWORD HKCU "${UNKEY}" "Master${marker}" 1
                    ${EndIf}
                ${EndIf}
                ${IfNot} ${FileExists} "${where}\${LEGACY}.lnk"
                    DeleteRegValue HKCU "${UNKEY}" "${marker}"
                ${EndIf}
            ${EndIf}
        ${Else}
            DeleteRegValue HKCU "${UNKEY}" "${marker}"
        ${EndIf}
    ${Else}
        ; A new installation cannot own pre-existing links.
        DeleteRegValue HKCU "${UNKEY}" "${marker}"
        DeleteRegValue HKCU "${UNKEY}" "Master${marker}"
    ${EndIf}
    ${If} ${create} == 1
    ${AndIf} $ExistingLink == 0
    ${AndIfNot} ${FileExists} "${where}\${NAME}.lnk"
        ClearErrors
        CreateShortcut "${where}\${NAME}.lnk" "$INSTDIR\${EXE}"
        ${IfNot} ${Errors}
            WriteRegDWORD HKCU "${UNKEY}" "Master${marker}" 1
        ${EndIf}
    ${EndIf}
    ClearErrors
!macroend

Section "$(MainComponent)" Main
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
        !insertmacro Fail "$(RegisterFailed)"
    ${EndIf}
    Goto done

    removeBothStages:
    Delete "$StagedUninstaller"
    removeAppStage:
    Delete "$Staged"
    failed:
    !insertmacro Fail "$(InstallFailed)"
    done:
SectionEnd

Section /o "$(DesktopComponent)" Desktop
    StrCpy $DesktopOptIn 1
SectionEnd

Section -Restart
    ; Silent updates may rename an existing desktop link, never recreate one.
    !insertmacro InstallLink "$SMPROGRAMS" "StartMenuShortcut" 1
    !insertmacro InstallLink "$DESKTOP" "DesktopShortcut" $DesktopOptIn
    ${If} $Updating == 1
        ClearErrors
        Exec '"$INSTDIR\${EXE}"'
        ${If} ${Errors}
            !insertmacro Fail "$(RestartFailed)"
        ${EndIf}
    ${EndIf}
SectionEnd

Function un.onInit
    !insertmacro Initialize
    ReadRegStr $0 HKCU "${UNKEY}" "InstallLocation"
    ${If} $0 != "$INSTDIR"
        !insertmacro Fail "$(MissingRegistration)"
    ${EndIf}
FunctionEnd

; Remove only links created by this installation that still point at its EXE.
!macro RemoveLink where label marker
    ClearErrors
    ReadRegDWORD $0 HKCU "${UNKEY}" "${marker}"
    ${IfNot} ${Errors}
    ${AndIf} $0 == 1
        !insertmacro CheckLink "${where}\${label}.lnk"
        ${If} $MatchesApp == 1
            Delete "${where}\${label}.lnk"
        ${EndIf}
    ${EndIf}
!macroend

Section "Uninstall"
    SetOutPath "$TEMP"
    ClearErrors
    Delete "$INSTDIR\${EXE}"
    ${If} ${Errors}
        !insertmacro Fail "$(CloseForRemoval)"
    ${EndIf}
    !insertmacro RemoveLink "$SMPROGRAMS" "${NAME}" "MasterStartMenuShortcut"
    !insertmacro RemoveLink "$DESKTOP" "${NAME}" "MasterDesktopShortcut"
    !insertmacro RemoveLink "$SMPROGRAMS" "${LEGACY}" "StartMenuShortcut"
    !insertmacro RemoveLink "$DESKTOP" "${LEGACY}" "DesktopShortcut"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
    DeleteRegKey HKCU "${UNKEY}"
SectionEnd
