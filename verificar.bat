@echo off
echo ====================================
echo  Yamamotto ADK - Verificacao Sistema
echo ====================================
echo.

echo Verificando Windows 11 / Dependencias...
echo.

echo Sistema Operacional:
systeminfo | findstr /B /C:"Nome do sistema operacional"
systeminfo | findstr /B /C:"Tipo de sistema"
echo.

echo .NET Runtime instalado:
dotnet --list-runtimes | findstr "Microsoft.WindowsDesktop.App"
echo.

echo Visual C++ Redistributable (x86):
echo Verificando no Registro...
reg query "HKLM\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" /v Version 2>nul
if %ERRORLEVEL% EQU 0 (
    echo [OK] VC++ Redistributable x86 encontrado
) else (
    echo [AVISO] VC++ Redistributable x86 NAO encontrado
    echo.
    echo SOLUCAO: Baixe e instale:
    echo https://aka.ms/vs/17/release/vc_redist.x86.exe
    echo.
)

echo.
echo Verificando arquivos do Yamamotto ADK...
if exist "WinFormsApp\bin\Publish\WinFormsApp.exe" (
    echo [OK] WinFormsApp.exe encontrado
    for %%f in (WinFormsApp\bin\Publish\WinFormsApp.exe) do echo     Tamanho: %%~zf bytes
) else (
    echo [ERRO] WinFormsApp.exe NAO encontrado - execute build.bat primeiro
)

if exist "WinFormsApp\bin\Publish\LockSDK.dll" (
    echo [OK] LockSDK.dll encontrado
    for %%f in (WinFormsApp\bin\Publish\LockSDK.dll) do echo     Tamanho: %%~zf bytes
) else (
    echo [ERRO] LockSDK.dll NAO encontrado
)

if exist "WinFormsApp\bin\Publish\yamamoto.ico" (
    echo [OK] yamamoto.ico encontrado
) else (
    echo [AVISO] yamamoto.ico NAO encontrado - icone pode nao aparecer
)

echo.
echo Verificando processos em execucao...
tasklist | findstr /i "WinFormsApp" >nul
if %ERRORLEVEL% EQU 0 (
    echo [INFO] WinFormsApp.exe esta rodando
) else (
    echo [INFO] WinFormsApp.exe nao esta rodando
)

echo.
echo Verificando pasta de integracao...
if exist "C:\Integracao\Txts" (
    echo [OK] C:\Integracao\Txts existe
    echo     Arquivos .txt: 
    dir "C:\Integracao\Txts\*.txt" /b 2>nul || echo     (nenhum arquivo)
) else (
    echo [INFO] C:\Integracao\Txts sera criada automaticamente
)

if exist "C:\Integracao\yamamotto.log" (
    echo [OK] Log encontrado - ultimas linhas:
    echo.
    powershell -Command "Get-Content 'C:\Integracao\yamamotto.log' -Tail 5"
) else (
    echo [INFO] Log sera criado automaticamente
)

echo.
echo ====================================
echo  Status: Pronto para execucao
echo ====================================
echo.
echo Para iniciar: execute WinFormsApp.exe da pasta bin\Publish
echo Para logs: monitore C:\Integracao\yamamotto.log
echo Para testes: crie arquivos .txt em C:\Integracao\Txts
echo.

pause