; Installer of PicPicker for Windows. Built by scripts/installer-windows.sh, which passes
;   VERSION          version of the application, e.g. 1.0.0 or 2.0.0-beta.1
;   NUMERIC_VERSION  its three numbers alone, e.g. 2.0.0, where Windows accepts nothing else
;   SOURCE_DIR  the package to install, e.g. publish/win-x64
;   OUT_FILE    the installer to create
;   ICON_FILE   icon of the installer and the uninstaller
;
; Installs for the current user only, so no administrator rights are needed: the files go to
; %LOCALAPPDATA%\Programs\PicPicker, everything in the registry to HKEY_CURRENT_USER.

Unicode true
SetCompressor /SOLID lzma
ManifestDPIAware true
RequestExecutionLevel user

!include "MUI2.nsh"

!define APP_NAME "PicPicker"
!define APP_EXE "PicPicker.exe"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}"
!define FOLDER_MENU_KEY "Software\Classes\Directory\shell\${APP_NAME}"
!define BACKGROUND_MENU_KEY "Software\Classes\Directory\Background\shell\${APP_NAME}"

Name "${APP_NAME}"
OutFile "${OUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\${APP_NAME}"

VIProductVersion "${NUMERIC_VERSION}.0"
VIAddVersionKey "ProductName" "${APP_NAME}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileDescription" "${APP_NAME} Setup"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" ""

!define MUI_ABORTWARNING
!define MUI_ICON "${ICON_FILE}"
!define MUI_UNICON "${ICON_FILE}"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

; The language of the installer follows the language of Windows; English is the fallback.
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "German"
!insertmacro MUI_LANGUAGE "Spanish"
!insertmacro MUI_LANGUAGE "French"
!insertmacro MUI_LANGUAGE "Italian"
!insertmacro MUI_LANGUAGE "Swedish"

LangString OpenInPicPicker ${LANG_ENGLISH} "Open in PicPicker"
LangString OpenInPicPicker ${LANG_GERMAN} "In PicPicker öffnen"
LangString OpenInPicPicker ${LANG_SPANISH} "Abrir en PicPicker"
LangString OpenInPicPicker ${LANG_FRENCH} "Ouvrir dans PicPicker"
LangString OpenInPicPicker ${LANG_ITALIAN} "Apri in PicPicker"
LangString OpenInPicPicker ${LANG_SWEDISH} "Öppna i PicPicker"
LangString SectionApplication ${LANG_ENGLISH} "PicPicker"
LangString SectionApplication ${LANG_GERMAN} "PicPicker"
LangString SectionApplication ${LANG_SPANISH} "PicPicker"
LangString SectionApplication ${LANG_FRENCH} "PicPicker"
LangString SectionApplication ${LANG_ITALIAN} "PicPicker"
LangString SectionApplication ${LANG_SWEDISH} "PicPicker"
LangString SectionContextMenu ${LANG_ENGLISH} "Explorer context menu"
LangString SectionContextMenu ${LANG_GERMAN} "Explorer-Kontextmenü"
LangString SectionContextMenu ${LANG_SPANISH} "Menú contextual del Explorador"
LangString SectionContextMenu ${LANG_FRENCH} "Menu contextuel de l’Explorateur"
LangString SectionContextMenu ${LANG_ITALIAN} "Menu contestuale di Esplora file"
LangString SectionContextMenu ${LANG_SWEDISH} "Utforskarens snabbmeny"
LangString DescriptionApplication ${LANG_ENGLISH} "The application and its entry in the Start menu."
LangString DescriptionApplication ${LANG_GERMAN} "Die Anwendung und ihr Eintrag im Startmenü."
LangString DescriptionApplication ${LANG_SPANISH} "La aplicación y su entrada en el menú Inicio."
LangString DescriptionApplication ${LANG_FRENCH} "L’application et son entrée dans le menu Démarrer."
LangString DescriptionApplication ${LANG_ITALIAN} "L’applicazione e la sua voce nel menu Start."
LangString DescriptionApplication ${LANG_SWEDISH} "Programmet och dess post på Start-menyn."
LangString DescriptionContextMenu ${LANG_ENGLISH} "Adds $\"Open in PicPicker$\" to the context menu of folders in the Explorer."
LangString DescriptionContextMenu ${LANG_GERMAN} "Ergänzt das Kontextmenü von Ordnern im Explorer um $\"In PicPicker öffnen$\"."
LangString DescriptionContextMenu ${LANG_SPANISH} "Añade $\"Abrir en PicPicker$\" al menú contextual de las carpetas en el Explorador."
LangString DescriptionContextMenu ${LANG_FRENCH} "Ajoute $\"Ouvrir dans PicPicker$\" au menu contextuel des dossiers dans l’Explorateur."
LangString DescriptionContextMenu ${LANG_ITALIAN} "Aggiunge $\"Apri in PicPicker$\" al menu contestuale delle cartelle in Esplora file."
LangString DescriptionContextMenu ${LANG_SWEDISH} "Lägger till $\"Öppna i PicPicker$\" i snabbmenyn för mappar i Utforskaren."

Section "$(SectionApplication)" SectionApplicationId
  SectionIn RO

  ; Files of a previous version that the new one no longer has must not stay behind.
  IfFileExists "$INSTDIR\uninstall.exe" 0 +2
    RMDir /r "$INSTDIR"

  SetOutPath "$INSTDIR"
  File /r "${SOURCE_DIR}/*"
  WriteUninstaller "$INSTDIR\uninstall.exe"

  CreateShortcut "$SMPROGRAMS\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"

  ; A context menu entry of a previous installation is removed; the section below adds it
  ; again if it is selected.
  DeleteRegKey HKCU "${FOLDER_MENU_KEY}"
  DeleteRegKey HKCU "${BACKGROUND_MENU_KEY}"

  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
SectionEnd

; On a folder and on the empty area inside an opened folder; PicPicker gets the folder as its
; argument, like from the Finder quick action on macOS.
Section "$(SectionContextMenu)" SectionContextMenuId
  WriteRegStr HKCU "${FOLDER_MENU_KEY}" "" "$(OpenInPicPicker)"
  WriteRegStr HKCU "${FOLDER_MENU_KEY}" "Icon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${FOLDER_MENU_KEY}\command" "" '"$INSTDIR\${APP_EXE}" "%1"'

  WriteRegStr HKCU "${BACKGROUND_MENU_KEY}" "" "$(OpenInPicPicker)"
  WriteRegStr HKCU "${BACKGROUND_MENU_KEY}" "Icon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${BACKGROUND_MENU_KEY}\command" "" '"$INSTDIR\${APP_EXE}" "%V"'
SectionEnd

Section "-EstimatedSize"
  SectionGetSize ${SectionApplicationId} $0
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" $0
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SectionApplicationId} "$(DescriptionApplication)"
  !insertmacro MUI_DESCRIPTION_TEXT ${SectionContextMenuId} "$(DescriptionContextMenu)"
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  DeleteRegKey HKCU "${FOLDER_MENU_KEY}"
  DeleteRegKey HKCU "${BACKGROUND_MENU_KEY}"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
  Delete "$SMPROGRAMS\${APP_NAME}.lnk"

  ; The folder is removed as a whole, so only if it really is an installation of PicPicker.
  IfFileExists "$INSTDIR\${APP_EXE}" 0 +2
    RMDir /r "$INSTDIR"
SectionEnd
