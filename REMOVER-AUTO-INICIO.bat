@echo off
setlocal

set STARTUP=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup
set LINK=%STARTUP%\Yamamotto ADK.lnk

if exist "%LINK%" (
    del "%LINK%"
    echo OK: inicializacao automatica removida.
) else (
    echo Aviso: atalho de auto-inicio nao foi encontrado.
)

pause
endlocal
