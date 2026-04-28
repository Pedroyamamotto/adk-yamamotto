@echo off
setlocal EnableExtensions EnableDelayedExpansion
echo ====================================
echo  Yamamotto ADK - Build (x86 only)
echo ====================================
echo.

cd /d "%~dp0WinFormsApp"

echo Finalizando processos em execucao...
taskkill /f /im WinFormsApp.exe >nul 2>&1
timeout /t 1 >nul

echo Limpando builds anteriores...
set "PUBLISH_DIR=C:\Integracao\YamamottoADK\Publish"
if exist "%PUBLISH_DIR%" rmdir /s /q "%PUBLISH_DIR%" >nul 2>&1
if exist "bin\Release" rmdir /s /q "bin\Release" >nul 2>&1
if not exist "C:\Integracao\YamamottoADK" mkdir "C:\Integracao\YamamottoADK" >nul 2>&1

echo.
set "DOTNET_EXE=dotnet"
where dotnet >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    if exist "%ProgramFiles%\dotnet\dotnet.exe" (
        set "DOTNET_EXE=%ProgramFiles%\dotnet\dotnet.exe"
        echo Usando .NET em: "!DOTNET_EXE!"
    ) else (
        echo [ERRO] .NET 9 SDK nao encontrado.
        echo.
        echo Instale com:
        echo winget install -e --id Microsoft.DotNet.SDK.9
        echo.
        pause
        exit /b 1
    )
)

echo Publicando aplicacao (Self-contained, Single File, x86)...
echo Destino: "%PUBLISH_DIR%"
"!DOTNET_EXE!" publish -c Release -o "%PUBLISH_DIR%"

if %ERRORLEVEL% EQU 0 (
    echo.
    echo Copiando arquivos necessarios...
    if exist "..\LockSDK.dll" (
        copy "..\LockSDK.dll" "%PUBLISH_DIR%\" >nul
    ) else (
        echo [AVISO] LockSDK.dll nao encontrada na raiz do projeto - build seguira em modo simulacao
    )
    if exist "..\yamamoto.ico" (
        copy "..\yamamoto.ico" "%PUBLISH_DIR%\" >nul
    )

    echo Copiando CardWriterTester-Demo...
    if exist "CardWriterTester-Demo" (
        xcopy /E /I /Y "CardWriterTester-Demo" "%PUBLISH_DIR%\CardWriterTester-Demo\" >nul
        echo CardWriterTester-Demo copiada do projeto.
    ) else if exist "C:\Program Files (x86)\CardOps Agent\CardWriterTester-Demo" (
        xcopy /E /I /Y "C:\Program Files (x86)\CardOps Agent\CardWriterTester-Demo" "%PUBLISH_DIR%\CardWriterTester-Demo\" >nul
        echo CardWriterTester-Demo copiada do CardOps Agent instalado.
    ) else (
        echo [AVISO] CardWriterTester-Demo nao encontrada. Copie manualmente para: %PUBLISH_DIR%\CardWriterTester-Demo\
    )
    
    echo.
    echo ====================================
    echo  Build concluido com sucesso!
    echo ====================================
    echo.
    echo Pasta de distribuicao: %PUBLISH_DIR%\
    echo.
    echo Arquivos gerados:
    dir "%PUBLISH_DIR%\*.exe" /b 2>nul
    if exist "%PUBLISH_DIR%\LockSDK.dll" echo LockSDK.dll
    if exist "%PUBLISH_DIR%\yamamoto.ico" echo yamamoto.ico
    echo.
    echo Tamanho do executavel:
    for %%f in ("%PUBLISH_DIR%\WinFormsApp.exe") do echo %%~zf bytes (~%%~zf:~0,-6% MB^)
    echo.
    echo ====================================
    echo  Requisitos Windows 11
    echo ====================================
    echo 1. Instale: VC++ Redistributable 2015-2022 (x86^)
    echo    https://aka.ms/vs/17/release/vc_redist.x86.exe
    echo.
    echo 2. Execute: WinFormsApp.exe
    echo.
    echo 3. Configure: Botao direito na bandeja ^> Configuracoes
    echo    ^> Iniciar com Windows
    echo.
    echo 4. Teste: Menu bandeja ^> Testar Cartao
    echo.
    echo IMPORTANTE: LockSDK.dll deve ficar na mesma pasta!
    echo.
) else (
    echo.
    echo ====================================
    echo  Erro durante o build!
    echo ====================================
    echo.
    echo Verifique se:
    echo - O .NET 9 SDK esta instalado
    echo - Nao ha processos travando arquivos
    echo - Tem permissoes de escrita na pasta
    echo.
)

pause