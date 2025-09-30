@echo off
echo ====================================
echo  Yamamotto ADK - Build (x86 only)
echo ====================================
echo.

cd /d "%~dp0WinFormsApp"

echo Finalizando processos em execucao...
taskkill /f /im WinFormsApp.exe >nul 2>&1
timeout /t 1 >nul

echo Limpando builds anteriores...
if exist "bin\Publish" rmdir /s /q "bin\Publish" >nul 2>&1
if exist "bin\Release" rmdir /s /q "bin\Release" >nul 2>&1

echo.
echo Publicando aplicacao (Self-contained, Single File, x86)...
dotnet publish -c Release -o "bin\Publish"

if %ERRORLEVEL% EQU 0 (
    echo.
    echo Copiando arquivos necessarios...
    copy "..\LockSDK.dll" "bin\Publish\" >nul
    copy "..\yamamoto.ico" "bin\Publish\" >nul
    
    echo.
    echo ====================================
    echo  Build concluido com sucesso!
    echo ====================================
    echo.
    echo Pasta de distribuicao: WinFormsApp\bin\Publish\
    echo.
    echo Arquivos gerados:
    dir "bin\Publish\*.exe" /b 2>nul
    echo LockSDK.dll
    echo yamamoto.ico
    echo.
    echo Tamanho do executavel:
    for %%f in (bin\Publish\WinFormsApp.exe) do echo %%~zf bytes (~%%~zf:~0,-6% MB^)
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