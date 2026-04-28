@echo off
setlocal EnableExtensions EnableDelayedExpansion

echo ====================================
echo  Yamamotto ADK - Desinstalador
echo ====================================
echo.

:: Solicita elevacao se necessario
net session >nul 2>&1
if not %ERRORLEVEL%==0 (
    echo Solicitando permissao de administrador...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

set "APP_NAME=Yamamotto ADK"
set "EXE_NAME=WinFormsApp.exe"
set "INSTALL_DIR=%ProgramFiles(x86)%\%APP_NAME%"
set "STARTUP_LINK=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\%APP_NAME%.lnk"
set "DESKTOP_LINK=%Public%\Desktop\%APP_NAME%.lnk"

echo Encerrando aplicacao...
taskkill /f /im "%EXE_NAME%" >nul 2>&1

echo Removendo atalhos...
if exist "%STARTUP_LINK%" del /f /q "%STARTUP_LINK%" >nul 2>&1
if exist "%DESKTOP_LINK%" del /f /q "%DESKTOP_LINK%" >nul 2>&1

echo Removendo pasta de instalacao...
if exist "%INSTALL_DIR%" rmdir /s /q "%INSTALL_DIR%"

echo.
echo ====================================
echo  Desinstalacao concluida
echo ====================================
echo.
echo Observacao: C:\Integracao\Txts e logs nao foram removidos.
echo.
pause
endlocal
