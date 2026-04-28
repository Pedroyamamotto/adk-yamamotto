@echo off
setlocal

set ROOT=%~dp0
set ROOT=%ROOT:~0,-1%

rem Localizar o executavel na pasta de publicacao ou no mesmo diretorio
set TARGET=%ROOT%\WinFormsApp\bin\Publish\WinFormsApp.exe
if not exist "%TARGET%" set TARGET=%ROOT%\WinFormsApp.exe
if not exist "%TARGET%" (
    echo ERRO: WinFormsApp.exe nao encontrado.
    echo Execute build.bat primeiro para gerar o executavel.
    pause
    exit /b 1
)

set STARTUP=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup
set LINK=%STARTUP%\Yamamotto ADK.lnk

powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell); $sc=$s.CreateShortcut('%LINK%'); $sc.TargetPath='%TARGET%'; $sc.WorkingDirectory='%~dp0WinFormsApp\bin\Publish'; $sc.WindowStyle=1; $sc.Description='Inicializacao automatica Yamamotto ADK'; $sc.Save()"

if exist "%LINK%" (
    echo OK: inicializacao automatica instalada.
    echo Atalho criado em: %LINK%
) else (
    echo ERRO: nao foi possivel criar atalho de inicializacao.
    pause
    exit /b 1
)

echo.
echo Na proxima vez que o Windows iniciar, o Yamamotto ADK abrira automaticamente.
pause
endlocal
