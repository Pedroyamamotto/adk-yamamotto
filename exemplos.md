# Arquivos de Exemplo para Teste

## Exemplo 1 - Check-in
Arquivo: `checkin_101.txt`
```
CHECKIN|HOTEL001|101|123456|2025-09-29 14:00|2025-09-30 12:00|0|3000
```

## Exemplo 2 - Check-out
Arquivo: `checkout_101.txt`
```
CHECKOUT|HOTEL001|101|123456||||0|3000
```

## Exemplo 3 - Check-in com flags especiais
Arquivo: `checkin_special_102.txt`
```
CHECKIN|HOTEL001|102|789012|2025-09-29 15:30|2025-10-01 11:00|1|5000
```

## Como testar:
1. Execute a aplicação `WinFormsApp.exe`
2. Crie a pasta `C:\Integracao\Txts` se não existir
3. Copie um dos exemplos acima para um arquivo .txt na pasta
4. A aplicação processará automaticamente
5. Verifique o log em `C:\Integracao\yamamotto.log`
6. O arquivo será movido para `C:\Integracao\Txts\Historico\`