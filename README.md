# Yamamotto ADK

Aplicação de integração com fechaduras digitais Yamamotto que monitora uma pasta de arquivos TXT para processar comandos de check-in/out automaticamente.

## 🎯 Funcionalidades

- **Monitoramento automático**: Monitora a pasta `C:\Integracao\Txts` para novos arquivos .txt
- **Processamento silencioso**: Executa comandos de check-in/out via SDK da Yamamotto
- **Execução em segundo plano**: Roda na bandeja do sistema sem interferir no usuário
- **Instância única**: Impede execução múltipla - apenas uma instância pode rodar por vez
- **Inicialização automática**: Pode ser configurada para iniciar com o Windows
- **Logs detalhados**: Mantém registro de todas as operações em `C:\Integracao\yamamotto.log`
- **Histórico de arquivos**: Move arquivos processados para subpasta `Historico`
- **Modo de simulação**: Funciona mesmo sem LockSDK.dll para testes

## 📋 Formato dos Arquivos TXT

Os arquivos devem conter uma linha no formato:
```
comando|hotel|quarto|cartão|checkin|checkout|flags|timeoutMs
```

### Exemplos:
```
CHECKIN|HOTEL001|101|123456|2025-09-29 14:00|2025-09-30 12:00|0|3000
CHECKOUT|HOTEL001|101|123456||||0|3000
```

### Campos:
- **comando**: CHECKIN ou CHECKOUT
- **hotel**: Código do hotel
- **quarto**: Número do quarto
- **cartão**: Número do cartão (usado no CHECKOUT)
- **checkin**: Data/hora de check-in (formato: YYYY-MM-DD HH:mm)
- **checkout**: Data/hora de check-out (formato: YYYY-MM-DD HH:mm)
- **flags**: Flags adicionais (normalmente 0)
- **timeoutMs**: Timeout em milissegundos (recomendado: 3000)

## 🚀 Instalação e Uso

### 1. Compilação
Execute o script `build.bat` na pasta raiz do projeto:
```bat
build.bat
```

### 2. Instalação
1. Copie os arquivos da pasta `WinFormsApp\bin\Publish\` para o local desejado
2. Execute `WinFormsApp.exe`
3. A aplicação aparecerá na bandeja do sistema com o ícone da Yamamotto

### 3. Configuração
- **Clique com botão direito** no ícone da bandeja
- Selecione **Configurações > Iniciar com Windows** para habilitar inicialização automática
- Use **Abrir pasta TXT** para acessar rapidamente a pasta monitorada
- Use **Ver Log** para verificar o histórico de operações

## 📁 Estrutura de Pastas

```
C:\Integracao\
├── Txts\                    # Pasta monitorada (criada automaticamente)
│   ├── Historico\          # Arquivos processados (criada automaticamente)
│   └── *.txt               # Arquivos de comando do PMS
└── yamamotto.log           # Log de operações
```

## 🔧 Menu da Bandeja

- **Abrir pasta TXT**: Abre a pasta `C:\Integracao\Txts` no Explorer
- **Ver Log**: Abre o arquivo de log no Notepad
- **Testar Cartão**: Executa teste de leitura de cartão
- **Configurações**: 
  - Iniciar com Windows: Liga/desliga inicialização automática
- **Sair**: Finaliza a aplicação

## 📊 Logs e Monitoramento

### Arquivo de Log
Localização: `C:\Integracao\yamamotto.log`

### Exemplos de entradas:
```
2025-09-29 14:30:15 - Monitoramento iniciado na pasta: C:\Integracao\Txts
2025-09-29 14:30:20 - Arquivo detectado: checkin_101.txt - Conteúdo: CHECKIN|HOTEL001|101|...
2025-09-29 14:30:21 - Processando comando: CHECKIN - Quarto: 101
2025-09-29 14:30:22 - CHECKIN executado - Resultado: 1, Cartão: 123456789
2025-09-29 14:30:22 - Arquivo movido para: C:\Integracao\Txts\Historico\20250929_143022_CHECKIN_OK_checkin_101.txt
```

### Códigos de Resultado
- **1**: Operação realizada com sucesso
- **-1**: Nenhum cartão detectado
- **-2**: Leitor não encontrado
- **-3**: Cartão inválido
- **-5**: Erro de leitura/escrita
- **-12**: Erro de comunicação

## 🛠️ Desenvolvimento

### Pré-requisitos
- .NET 9.0 SDK
- Windows 10/11
- Visual Studio 2022 (opcional)

### Arquivos importantes
- `MainForm.cs`: Interface principal e lógica de monitoramento
- `LockSdk.cs`: Wrapper para funções da LockSDK.dll
- `AutoStartManager.cs`: Gerenciamento de inicialização automática
- `LockSDK.dll`: Biblioteca nativa da Yamamotto
- `yamamoto.ico`: Ícone da aplicação

### Compilação manual
```bash
cd WinFormsApp
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true -o bin\Publish
```

## 🔍 Solução de Problemas

### Erro de Arquitetura (0x8007000B)
Este erro indica incompatibilidade entre a aplicação e a LockSDK.dll:

**Solução:**
1. **Teste primeiro**: Use `WinFormsApp.exe` (versão 32-bit)
2. Se não funcionar, a DLL pode ser 64-bit - solicite versão correta ao fornecedor
3. A aplicação agora mostra logs detalhados sobre arquitetura

### Aplicação não aparece na bandeja
- Verifique se o arquivo `yamamoto.ico` está presente
- Verifique as configurações de notificação do Windows

### Comandos não são processados
- Verifique se a pasta `C:\Integracao\Txts` existe e tem permissões de escrita
- Verifique o formato dos arquivos TXT
- Consulte o arquivo de log para detalhes dos erros

### SDK não funciona
- Verifique se `LockSDK.dll` está na mesma pasta do executável
- Teste a versão 32-bit (`WinFormsApp.exe`) primeiro
- Verifique se o leitor de cartões está conectado e funcionando
- Execute um teste de cartão pelo menu da bandeja

### Não inicia com Windows
- Execute a aplicação como administrador uma vez
- Use o menu de configurações para habilitar novamente
- Verifique as configurações de UAC do Windows

## 📝 Licença

Copyright © Yamamotto 2025. Todos os direitos reservados.
- `Program.cs` - app entry
- `MainForm.cs` / `MainForm.Designer.cs` - UI with Open/Close buttons
- `LockSdk.cs` - P/Invoke wrappers (adjust signatures to match `LockSDK.h`)
- `yamamoto.ico` - icon is linked from the parent folder
- `LockSDK.dll` - expected to be present in parent folder; copied to output on build

Build and run (Windows, PowerShell):

```powershell
cd "c:\Users\Yamamotto-dev\Desktop\adk yamamotto\WinFormsApp";
dotnet build -c Debug;
dotnet run -c Debug --project .;
```

Notes:
- The P/Invoke signatures in `LockSdk.cs` are placeholders. Open `..\LockSDK.h` and update the signatures (return types, parameter types, calling convention) to match the real SDK.
- If the native DLL depends on other runtimes, ensure those are available (VC++ redistributable, etc.).
- The project targets `net6.0-windows`. You can change TargetFramework in the `.csproj` if you prefer a different SDK.
