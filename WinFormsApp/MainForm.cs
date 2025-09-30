using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace WinFormsApp
{
    public partial class MainForm : Form
    {
        private NotifyIcon? trayIcon;
        private FileSystemWatcher? fileWatcher;
        private const string WATCH_FOLDER = @"C:\Integracao\Txts";
        private const string LOG_FILE = @"C:\Integracao\yamamotto.log";

        public MainForm()
        {
            InitializeComponent();
            SetupTrayIcon();
            SetupFileWatcher();
            InitializeLockSDK();
        }

        private void SetupTrayIcon()
        {
            try
            {
                trayIcon = new NotifyIcon();
                
                // Tentar carregar o ícone de diferentes locais
                string iconPath = Path.Combine(Application.StartupPath, "yamamoto.ico");
                if (File.Exists(iconPath))
                {
                    trayIcon.Icon = new Icon(iconPath);
                    WriteLog($"Ícone carregado de: {iconPath}");
                }
                else
                {
                    // Tentar carregar de recursos embedded ou usar ícone padrão
                    try
                    {
                        // Usar ícone da aplicação se disponível
                        trayIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                        WriteLog("Usando ícone extraído do executável");
                    }
                    catch
                    {
                        // Fallback para ícone do sistema
                        trayIcon.Icon = SystemIcons.Application;
                        WriteLog("Usando ícone padrão do sistema");
                    }
                }

                trayIcon.Text = "Yamamotto ADK";
                trayIcon.Visible = true;

                // Criar menu de contexto
                var contextMenu = new ContextMenuStrip();
                contextMenu.Items.Add("Abrir pasta TXT", null, OpenTxtFolder);
                contextMenu.Items.Add("Ver Log", null, OpenLogFile);
                contextMenu.Items.Add("-"); // Separador
                contextMenu.Items.Add("Testar Cartão", null, TestCard);
                contextMenu.Items.Add("-"); // Separador
                
                // Submenu para configurações
                var configMenu = new ToolStripMenuItem("Configurações");
                var autoStartItem = new ToolStripMenuItem("Iniciar com Windows", null, ToggleAutoStart);
                autoStartItem.Checked = AutoStartManager.IsAutoStartEnabled();
                configMenu.DropDownItems.Add(autoStartItem);
                contextMenu.Items.Add(configMenu);
                
                contextMenu.Items.Add("-"); // Separador
                contextMenu.Items.Add("Sair", null, ExitApplication);

                trayIcon.ContextMenuStrip = contextMenu;

                // Evento de duplo clique para mostrar a janela
                trayIcon.DoubleClick += (s, e) => {
                    this.Show();
                    this.WindowState = FormWindowState.Normal;
                    this.ShowInTaskbar = true;
                };
            }
            catch (Exception ex)
            {
                WriteLog($"Erro ao configurar ícone da bandeja: {ex.Message}");
            }
        }

        private void SetupFileWatcher()
        {
            try
            {
                // Criar pasta se não existir
                if (!Directory.Exists(WATCH_FOLDER))
                {
                    Directory.CreateDirectory(WATCH_FOLDER);
                    WriteLog($"Pasta criada: {WATCH_FOLDER}");
                }

                // Configurar FileSystemWatcher
                fileWatcher = new FileSystemWatcher(WATCH_FOLDER, "*.txt");
                fileWatcher.Created += OnFileCreated;
                fileWatcher.EnableRaisingEvents = true;

                WriteLog($"Monitoramento iniciado na pasta: {WATCH_FOLDER}");
            }
            catch (Exception ex)
            {
                WriteLog($"Erro ao configurar monitoramento de arquivos: {ex.Message}");
            }
        }

        private void InitializeLockSDK()
        {
            try
            {
                // Verificar se a DLL existe
                string dllPath = Path.Combine(Application.StartupPath, "LockSDK.dll");
                if (!File.Exists(dllPath))
                {
                    WriteLog($"AVISO: LockSDK.dll não encontrada em: {dllPath}");
                    WriteLog("A aplicação funcionará em modo de simulação para testes");
                    return;
                }

                WriteLog($"LockSDK.dll encontrada em: {dllPath}");
                
                // Verificar arquitetura da aplicação
                string appArch = Environment.Is64BitProcess ? "64-bit" : "32-bit";
                WriteLog($"Aplicação rodando em modo: {appArch}");

                // Tentar configurar o SDK
                int result = LockSdk.TP_Configuration(1);
                WriteLog($"LockSDK inicializado com resultado: {result} ({GetErrorDescription(result)})");
                
                if (result != (int)LockSdk.ERROR_TYPE.OPR_OK)
                {
                    WriteLog($"AVISO: LockSDK retornou código de erro: {result} ({GetErrorDescription(result)})");
                    WriteLog("Verifique se o leitor de cartões está conectado");
                }
            }
            catch (System.DllNotFoundException ex)
            {
                WriteLog($"DLL não encontrada: {ex.Message}");
                WriteLog("Certifique-se de que LockSDK.dll está na mesma pasta do executável");
            }
            catch (System.BadImageFormatException ex)
            {
                string appArch = Environment.Is64BitProcess ? "64-bit" : "32-bit";
                string expectedArch = Environment.Is64BitProcess ? "32-bit" : "64-bit";
                WriteLog($"ERRO DE ARQUITETURA: {ex.Message}");
                WriteLog($"Aplicação está rodando em {appArch}, mas a LockSDK.dll parece ser {expectedArch}");
                WriteLog("SOLUÇÃO: Recompile a aplicação para a arquitetura correta ou obtenha a DLL compatível");
                WriteLog("A aplicação funcionará em modo de simulação");
            }
            catch (Exception ex)
            {
                WriteLog($"Erro ao inicializar LockSDK: {ex.Message}");
                WriteLog($"Tipo da exceção: {ex.GetType().Name}");
                WriteLog("A aplicação funcionará em modo de simulação");
            }
        }

        private string GetErrorDescription(int errorCode)
        {
            return errorCode switch
            {
                1 => "Sucesso",
                -1 => "Nenhum cartão detectado",
                -2 => "Leitor não encontrado",
                -3 => "Cartão inválido",
                -4 => "Tipo de cartão incorreto",
                -5 => "Erro de leitura/escrita",
                -6 => "Porta não aberta",
                -11 => "Porta em uso",
                -12 => "Erro de comunicação",
                _ => $"Código desconhecido: {errorCode}"
            };
        }

        private void OnFileCreated(object sender, FileSystemEventArgs e)
        {
            try
            {
                // Aguardar arquivo estar disponível
                System.Threading.Thread.Sleep(500);

                if (!File.Exists(e.FullPath))
                    return;

                string content = File.ReadAllText(e.FullPath).Trim();
                WriteLog($"Arquivo detectado: {e.Name} - Conteúdo: {content}");

                ProcessCommand(content, e.FullPath);
            }
            catch (Exception ex)
            {
                WriteLog($"Erro ao processar arquivo {e.Name}: {ex.Message}");
            }
        }

        private void ProcessCommand(string commandLine, string filePath)
        {
            try
            {
                var parts = commandLine.Split('|');
                if (parts.Length < 8)
                {
                    WriteLog($"Formato inválido. Esperado 8 campos, encontrado {parts.Length}");
                    return;
                }

                string comando = parts[0].Trim().ToUpper();
                string hotel = parts[1].Trim();
                string quarto = parts[2].Trim();
                string cartao = parts[3].Trim();
                string checkin = parts[4].Trim();
                string checkout = parts[5].Trim();
                string flags = parts[6].Trim();
                string timeoutMs = parts[7].Trim();

                WriteLog($"Processando comando: {comando} - Quarto: {quarto}");

                int result = -999;
                StringBuilder cardSnr = new StringBuilder(64);

                switch (comando)
                {
                    case "CHECKIN":
                        try
                        {
                            result = LockSdk.TP_MakeGuestCardEx2(cardSnr, quarto, checkin, checkout, 
                                int.Parse(flags), int.Parse(timeoutMs));
                            WriteLog($"CHECKIN executado - Resultado: {result} ({GetErrorDescription(result)}), Cartão: {cardSnr}");
                        }
                        catch (System.DllNotFoundException)
                        {
                            WriteLog("CHECKIN simulado - LockSDK.dll não disponível");
                            result = 1; // Simular sucesso para teste
                            cardSnr.Append("SIMULADO_123456");
                        }
                        catch (System.BadImageFormatException)
                        {
                            WriteLog("CHECKIN simulado - Erro de arquitetura da DLL");
                            result = 1; // Simular sucesso para teste
                            cardSnr.Append("SIMULADO_123456");
                        }
                        break;

                    case "CHECKOUT":
                        try
                        {
                            result = LockSdk.TP_CancelCardEx2(cartao, int.Parse(timeoutMs));
                            WriteLog($"CHECKOUT executado - Resultado: {result} ({GetErrorDescription(result)})");
                        }
                        catch (System.DllNotFoundException)
                        {
                            WriteLog("CHECKOUT simulado - LockSDK.dll não disponível");
                            result = 1; // Simular sucesso para teste
                        }
                        catch (System.BadImageFormatException)
                        {
                            WriteLog("CHECKOUT simulado - Erro de arquitetura da DLL");
                            result = 1; // Simular sucesso para teste
                        }
                        break;

                    default:
                        WriteLog($"Comando não reconhecido: {comando}");
                        break;
                }

                // Mover arquivo processado para subpasta
                MoveProcessedFile(filePath, comando, result);
            }
            catch (Exception ex)
            {
                WriteLog($"Erro ao processar comando: {ex.Message}");
            }
        }

        private void MoveProcessedFile(string filePath, string comando, int result)
        {
            try
            {
                string fileName = Path.GetFileName(filePath);
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string status = (result == 1) ? "OK" : "ERROR";
                
                string historyFolder = Path.Combine(WATCH_FOLDER, "Historico");
                if (!Directory.Exists(historyFolder))
                    Directory.CreateDirectory(historyFolder);

                string newFileName = $"{timestamp}_{comando}_{status}_{fileName}";
                string newPath = Path.Combine(historyFolder, newFileName);

                File.Move(filePath, newPath);
                WriteLog($"Arquivo movido para: {newPath}");
            }
            catch (Exception ex)
            {
                WriteLog($"Erro ao mover arquivo: {ex.Message}");
                // Se não conseguir mover, pelo menos delete o original
                try { File.Delete(filePath); } catch { }
            }
        }

        private void WriteLog(string message)
        {
            try
            {
                string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";
                
                // Criar pasta do log se não existir
                string? logDir = Path.GetDirectoryName(LOG_FILE);
                if (!string.IsNullOrEmpty(logDir) && !Directory.Exists(logDir))
                    Directory.CreateDirectory(logDir);

                File.AppendAllText(LOG_FILE, logEntry);
            }
            catch
            {
                // Silencioso se não conseguir escrever no log
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            // Ocultar a janela principal na inicialização
            this.Hide();
            this.ShowInTaskbar = false;
            base.OnLoad(e);
        }

        protected override void SetVisibleCore(bool value)
        {
            // Impedir que a janela apareça na inicialização
            base.SetVisibleCore(false);
        }

        // Event handlers para o menu de contexto
        private void OpenTxtFolder(object? sender, EventArgs e)
        {
            try
            {
                if (Directory.Exists(WATCH_FOLDER))
                    System.Diagnostics.Process.Start("explorer.exe", WATCH_FOLDER);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao abrir pasta: {ex.Message}", "Erro", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenLogFile(object? sender, EventArgs e)
        {
            try
            {
                if (File.Exists(LOG_FILE))
                    System.Diagnostics.Process.Start("notepad.exe", LOG_FILE);
                else
                    MessageBox.Show("Arquivo de log não encontrado.", "Informação", 
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao abrir log: {ex.Message}", "Erro", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TestCard(object? sender, EventArgs e)
        {
            try
            {
                var sb = new StringBuilder(64);
                int res = LockSdk.TP_GetCardSnr(sb);
                string message = $"TP_GetCardSnr retornou: {res} ({GetErrorDescription(res)})\nNúmero do cartão: {sb}";
                WriteLog($"Teste de cartão executado - {message}");
                MessageBox.Show(message, "Teste do SDK - Yamamotto ADK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.DllNotFoundException)
            {
                string message = "LockSDK.dll não encontrada.\nFuncionando em modo de simulação.";
                WriteLog(message);
                MessageBox.Show(message, "Teste do SDK - Yamamotto ADK", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (System.BadImageFormatException)
            {
                string appArch = Environment.Is64BitProcess ? "64-bit" : "32-bit";
                string expectedArch = Environment.Is64BitProcess ? "32-bit" : "64-bit";
                string message = $"Erro de arquitetura!\n\nAplicação: {appArch}\nDLL esperada: {expectedArch}\n\nRecompile para a arquitetura correta.";
                WriteLog($"Erro de arquitetura no teste: {message}");
                MessageBox.Show(message, "Erro de Arquitetura - Yamamotto ADK", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                string errorMsg = $"Erro no teste: {ex.Message}";
                WriteLog(errorMsg);
                MessageBox.Show(errorMsg, "Erro - Yamamotto ADK", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExitApplication(object? sender, EventArgs e)
        {
            WriteLog("Aplicação finalizada pelo usuário");
            Application.Exit();
        }

        private void ToggleAutoStart(object? sender, EventArgs e)
        {
            try
            {
                if (sender is ToolStripMenuItem menuItem)
                {
                    bool currentState = AutoStartManager.IsAutoStartEnabled();
                    bool newState = !currentState;
                    
                    if (AutoStartManager.SetAutoStart(newState))
                    {
                        menuItem.Checked = newState;
                        string message = newState ? "Inicialização automática habilitada" : "Inicialização automática desabilitada";
                        WriteLog(message);
                        MessageBox.Show(message, "Configuração", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        WriteLog("Erro ao alterar configuração de inicialização automática");
                        MessageBox.Show("Erro ao alterar configuração de inicialização automática", "Erro", 
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                string errorMsg = $"Erro ao configurar inicialização automática: {ex.Message}";
                WriteLog(errorMsg);
                MessageBox.Show(errorMsg, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                trayIcon?.Dispose();
                fileWatcher?.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        // Manter os métodos originais para compatibilidade
        private void btnOpen_Click(object? sender, EventArgs e)
        {
            TestCard(sender, e);
        }

        private void btnClose_Click(object? sender, EventArgs e)
        {
            // Exemplo de cancelamento de cartão
            string exampleSnr = "";
            int res = LockSdk.TP_CancelCardEx2(exampleSnr, 3000);
            string message = $"TP_CancelCardEx2 retornou: {res}";
            WriteLog(message);
            MessageBox.Show(message, "Cancel Card", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
