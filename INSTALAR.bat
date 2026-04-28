@echo off
setlocal EnableExtensions EnableDelayedExpansion

echo ====================================
echo  Yamamotto ADK - Instalador
echo ====================================
echo.

:: Solicita elevacao se necessario
net session >nul 2>&1
if not %ERRORLEVEL%==0 (
    echo Solicitando permissao de administrador...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

set "ROOT=%~dp0"
set "ROOT=%ROOT:~0,-1%"
set "APP_NAME=Yamamotto ADK"
set "EXE_NAME=WinFormsApp.exe"
set "INSTALL_DIR=%ProgramFiles(x86)%\%APP_NAME%"
set "STARTUP_DIR=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup"
set "STARTUP_LINK=%STARTUP_DIR%\%APP_NAME%.lnk"
set "DESKTOP_DIR=%Public%\Desktop"
set "DESKTOP_LINK=%DESKTOP_DIR%\%APP_NAME%.lnk"
set "INTEGRACAO_DIR=C:\Integracao\Txts"

set "SOURCE_DIR="
if exist "C:\Integracao\YamamottoADK\Publish\%EXE_NAME%" set "SOURCE_DIR=C:\Integracao\YamamottoADK\Publish"
if not defined SOURCE_DIR if exist "%ROOT%\WinFormsApp\bin\Release\net9.0-windows\win-x86\publish\%EXE_NAME%" set "SOURCE_DIR=%ROOT%\WinFormsApp\bin\Release\net9.0-windows\win-x86\publish"
if not defined SOURCE_DIR if exist "%ROOT%\WinFormsApp\bin\Publish\%EXE_NAME%" set "SOURCE_DIR=%ROOT%\WinFormsApp\bin\Publish"
if not defined SOURCE_DIR (
    echo [ERRO] Nao encontrei build publicado.
    echo Execute build.bat antes de instalar.
    pause
    exit /b 1
)

echo Origem: %SOURCE_DIR%
echo Destino: %INSTALL_DIR%
echo.

echo Finalizando processo em execucao...
taskkill /f /im "%EXE_NAME%" >nul 2>&1

echo Criando pasta de instalacao...
if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%" >nul 2>&1
if not exist "%INTEGRACAO_DIR%" mkdir "%INTEGRACAO_DIR%" >nul 2>&1

if exist "%INSTALL_DIR%\appsettings.json" (
    copy /Y "%INSTALL_DIR%\appsettings.json" "%TEMP%\yamamotto.appsettings.keep.json" >nul 2>&1
)

echo Copiando arquivos da aplicacao...
xcopy /E /I /Y "%SOURCE_DIR%\*" "%INSTALL_DIR%\" >nul
if %ERRORLEVEL% GEQ 4 (
    echo [ERRO] Falha ao copiar arquivos para a pasta de instalacao.
    pause
    exit /b 1
)

if exist "%TEMP%\yamamotto.appsettings.keep.json" (
    copy /Y "%TEMP%\yamamotto.appsettings.keep.json" "%INSTALL_DIR%\appsettings.json" >nul 2>&1
    del /f /q "%TEMP%\yamamotto.appsettings.keep.json" >nul 2>&1
)

echo Criando atalho de inicializacao automatica...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell); $sc=$s.CreateShortcut('%STARTUP_LINK%'); $sc.TargetPath='%INSTALL_DIR%\%EXE_NAME%'; $sc.WorkingDirectory='%INSTALL_DIR%'; $sc.WindowStyle=1; $sc.Description='Inicializacao automatica Yamamotto ADK'; $sc.Save()"

echo Criando atalho na area de trabalho...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell); $sc=$s.CreateShortcut('%DESKTOP_LINK%'); $sc.TargetPath='%INSTALL_DIR%\%EXE_NAME%'; $sc.WorkingDirectory='%INSTALL_DIR%'; $sc.WindowStyle=1; $sc.Description='Yamamotto ADK'; $sc.Save()"

echo.
echo ====================================
echo  Instalacao concluida com sucesso
echo ====================================
echo.
echo Aplicacao: %INSTALL_DIR%\%EXE_NAME%
echo Auto-inicio: %STARTUP_LINK%
echo Integracao TXT: %INTEGRACAO_DIR%
echo.
echo Iniciando aplicacao...
start "" "%INSTALL_DIR%\%EXE_NAME%"

echo.
pause
endlocal
