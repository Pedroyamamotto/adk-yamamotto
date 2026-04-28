@echo off
echo ====================================
echo  Yamamotto ADK - Suite de Testes
echo ====================================
echo.

echo [TESTE 1] Verificando arquivos necessarios...
set "APP_DIR=C:\Integracao\YamamottoADK\Publish"
if not exist "%APP_DIR%\WinFormsApp.exe" set "APP_DIR=WinFormsApp\bin\Publish"
echo Usando aplicacao em: %APP_DIR%\

if exist "%APP_DIR%\WinFormsApp.exe" (
    echo [OK] WinFormsApp.exe encontrado
) else (
    echo [ERRO] WinFormsApp.exe NAO encontrado - execute build.bat primeiro
    pause
    exit /b
)

set "SIMULATION_MODE=0"
if exist "%APP_DIR%\LockSDK.dll" (
    echo [OK] LockSDK.dll encontrado
) else (
    echo [AVISO] LockSDK.dll NAO encontrada
    echo         Os testes seguirao em modo simulacao
    set "SIMULATION_MODE=1"
)

echo.
echo [TESTE 2] Limpando ambiente de teste...
if not exist "C:\Integracao\Txts" mkdir "C:\Integracao\Txts" >nul 2>&1
taskkill /f /im WinFormsApp.exe >nul 2>&1
timeout /t 2 >nul

if exist "C:\Integracao\Txts\*.txt" (
    echo Removendo arquivos de teste antigos...
    del "C:\Integracao\Txts\*.txt" >nul 2>&1
)

echo.
echo [TESTE 3] Iniciando aplicacao...
echo Aguarde 5 segundos para inicializacao completa...
start "" "%APP_DIR%\WinFormsApp.exe"
timeout /t 5 >nul

echo.
echo [TESTE 4] Verificando se aplicacao iniciou...
tasklist | findstr /i "WinFormsApp" >nul
if %ERRORLEVEL% EQU 0 (
    echo [OK] Aplicacao rodando
) else (
    echo [ERRO] Aplicacao nao iniciou
    pause
    exit /b
)

echo.
echo [TESTE 5] Verificando logs de inicializacao...
if exist "C:\Integracao\yamamotto.log" (
    echo [OK] Log criado
    echo Ultimas linhas do log:
    powershell -Command "Get-Content 'C:\Integracao\yamamotto.log' -Tail 3"
) else (
    echo [AVISO] Log nao criado ainda
)

echo.
echo [TESTE 6] Testando processamento CHECKIN...
echo Criando arquivo de teste CHECKIN...
echo CHECKIN^|HOTEL001^|101^|123456^|2025-09-30 14:00^|2025-10-01 12:00^|0^|3000 > "C:\Integracao\Txts\teste_checkin_auto.txt"
echo Aguardando processamento...
timeout /t 3 >nul

echo.
echo [TESTE 7] Verificando processamento CHECKIN...
if exist "C:\Integracao\Txts\teste_checkin_auto.txt" (
    echo [AVISO] Arquivo ainda existe - pode nao ter sido processado
) else (
    echo [OK] Arquivo foi processado e movido
)

echo.
echo [TESTE 8] Testando processamento CHECKOUT...
echo Criando arquivo de teste CHECKOUT...
echo CHECKOUT^|HOTEL001^|101^|123456^|^|^|^|0^|3000 > "C:\Integracao\Txts\teste_checkout_auto.txt"
echo Aguardando processamento...
timeout /t 3 >nul

echo.
echo [TESTE 9] Verificando processamento CHECKOUT...
if exist "C:\Integracao\Txts\teste_checkout_auto.txt" (
    echo [AVISO] Arquivo ainda existe - pode nao ter sido processado
) else (
    echo [OK] Arquivo foi processado e movido
)

echo.
echo [TESTE 10] Verificando pasta Historico...
if exist "C:\Integracao\Txts\Historico" (
    echo [OK] Pasta Historico criada
    echo Arquivos no historico:
    dir "C:\Integracao\Txts\Historico\*teste*" /b 2>nul || echo ^(nenhum arquivo de teste^)
) else (
    echo [AVISO] Pasta Historico nao criada
)

echo.
echo [TESTE 11] Verificando logs finais...
echo Ultimas 10 linhas do log:
powershell -Command "Get-Content 'C:\Integracao\yamamotto.log' -Tail 10" 2>nul || echo (erro ao ler log)

echo.
echo [TESTE 12] Testando comando manual...
echo Deseja testar o comando 'Testar Cartao' no menu da bandeja?
echo 1. Clique com botao direito no icone da bandeja (Yamamotto ADK)
echo 2. Selecione "Testar Cartao"
echo 3. Observe a mensagem que aparece
echo.
pause

echo.
echo ====================================
echo  Resumo dos Testes
echo ====================================
echo.
echo Status da aplicacao:
tasklist | findstr /i "WinFormsApp" >nul
if %ERRORLEVEL% EQU 0 (
    echo [OK] Aplicacao rodando na bandeja
) else (
    echo [ERRO] Aplicacao nao esta rodando
)

echo.
echo Arquivos processados hoje:
dir "C:\Integracao\Txts\Historico\*%date:~6,4%%date:~3,2%%date:~0,2%*" /b 2>nul || echo ^(nenhum arquivo processado hoje^)

echo.
echo Para parar a aplicacao: taskkill /f /im WinFormsApp.exe
echo Para ver logs: notepad C:\Integracao\yamamotto.log
echo.

pause