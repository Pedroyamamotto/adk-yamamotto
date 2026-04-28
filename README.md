# Yamamotto ADK

Aplicação de integração com fechaduras digitais Yamamotto que monitora uma pasta de arquivos TXT para processar comandos de check-in/out automaticamente.

## 🎯 Funcionalidades

- **Monitoramento automático**: Monitora a pasta `C:\Integracao\Txts` para novos arquivos .txt
- **Processamento silencioso**: Executa comandos de check-in/out via `CardWriterTester.exe` (mesmo padrão do original)
- **Execução em segundo plano**: Roda na bandeja do sistema sem interferir no usuário
- **Instância única**: Impede execução múltipla - apenas uma instância pode rodar por vez
- **Inicialização automática**: Pode ser configurada para iniciar com o Windows
- **Logs detalhados**: Mantém registro de todas as operações em `C:\Integracao\yamamotto.log`
- **Histórico de arquivos**: Move arquivos processados para subpasta `Historico`
- **Configuração por arquivo**: Usa `appsettings.json` para pasta monitorada, log e CardWriter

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

### 2. Instalação (igual ao fluxo original)
Execute o instalador da raiz do projeto:
```bat
INSTALAR.bat
```

O instalador faz automaticamente:
- Copia a aplicação publicada para `C:\Program Files (x86)\Yamamotto ADK`
- Cria atalho de auto-início em `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`
- Cria atalho na área de trabalho
- Prepara a pasta `C:\Integracao\Txts`
- Inicia a aplicação em bandeja

Para remover:
```bat
DESINSTALAR.bat
```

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
- **Dashboard**: Abre painel com abas de Logs, Configuração e Teste
- **Reiniciar Monitoramento**: Recarrega `appsettings.json` sem reinstalar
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

### Resultado das operações
- O executável principal chama `CardWriterTester.exe` por subprocesso
- O resultado e o `CardSnr` (quando existir) são gravados no log
- Arquivos processados são movidos para `Historico` com sufixo `OK` ou `ERRO`

## 🛠️ Desenvolvimento

### Pré-requisitos
- .NET 9.0 SDK
- Windows 10/11
- Visual Studio 2022 (opcional)

### Arquivos importantes
- `Program.cs`: Inicialização em modo bandeja (ApplicationContext)
- `YamamottoTrayContext.cs`: Menu de bandeja e ciclo de vida do monitor
- `TxtFolderMonitor.cs`: Watcher da pasta TXT e execução dos comandos
- `CardWriterProcessClient.cs`: Chamada do `CardWriterTester.exe`
- `MainDashboardForm.cs`: Interface principal (Logs, Configuração e Teste)
- `YamamottoConfig.cs`: Estrutura de configuração do `appsettings.json`
- `build.bat`: Publish + cópia do `CardWriterTester-Demo`
- `INSTALAR.bat`: Instalação completa em máquina de destino

### Compilação manual
```bash
cd WinFormsApp
dotnet publish -c Release -o bin\Publish
```

## 🔍 Solução de Problemas

### CardWriter não encontrado
Se aparecer erro de executável ausente no log:

**Solução:**
1. Verifique se existe `CardWriterTester-Demo\CardWriterTester.exe` na pasta instalada
2. Ajuste o caminho em `appsettings.json` ou no Dashboard
3. Rode novamente `build.bat` e `INSTALAR.bat`

### Aplicação não aparece na bandeja
- Verifique se o arquivo `yamamoto.ico` está presente
- Verifique as configurações de notificação do Windows

### Comandos não são processados
- Verifique se a pasta `C:\Integracao\Txts` existe e tem permissões de escrita
- Verifique o formato dos arquivos TXT
- Consulte o arquivo de log para detalhes dos erros

### Gravação de cartão falha
- Verifique se `CardWriterTester-Demo` foi copiado junto com a aplicação
- Verifique se o leitor de cartões está conectado e funcionando
- Consulte as últimas linhas de `C:\Integracao\yamamotto.log`

### Não inicia com Windows
- Execute a aplicação como administrador uma vez
- Use o menu de configurações para habilitar novamente
- Verifique as configurações de UAC do Windows

## 📝 Licença

Copyright © Yamamotto 2025. Todos os direitos reservados.
