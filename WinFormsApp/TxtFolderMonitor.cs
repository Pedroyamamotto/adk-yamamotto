namespace WinFormsApp;

/// <summary>
/// Monitora continuamente a pasta de integração e processa arquivos .txt
/// com comandos CHECKIN/CHECKOUT via LockSDK da Yamamotto.
/// Formato esperado: comando|hotel|quarto|cartão|checkin|checkout|flags|timeoutMs
/// </summary>
public class TxtFolderMonitor
{
    private FileSystemWatcher? _watcher;
    private readonly FileLogger _logger;
    private YamamottoConfig _config;

    public event Action<string>? StatusChanged;
    public event Action<string, bool>? OperationCompleted;

    public TxtFolderMonitor(YamamottoConfig config, FileLogger logger)
    {
        _config = config;
        _logger = logger;
    }

    public void Start()
    {
        Stop();
        try
        {
            if (!Directory.Exists(_config.WatchFolder))
            {
                Directory.CreateDirectory(_config.WatchFolder);
                _logger.Info($"Pasta criada: {_config.WatchFolder}");
            }

            _watcher = new FileSystemWatcher(_config.WatchFolder, "*.txt")
            {
                EnableRaisingEvents = true
            };
            _watcher.Created += OnFileCreated;

            LogCardWriterStatus();

            StatusChanged?.Invoke($"monitorando {_config.WatchFolder}");
            _logger.Info($"✅ Monitoramento iniciado: {_config.WatchFolder}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Erro ao iniciar monitoramento");
            StatusChanged?.Invoke("erro ao iniciar");
        }
    }

    public void Stop()
    {
        if (_watcher != null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _watcher = null;
        }
        StatusChanged?.Invoke("parado");
    }

    public void Restart(YamamottoConfig newConfig)
    {
        _config = newConfig;
        Start();
    }

    private void LogCardWriterStatus()
    {
        var client = new CardWriterProcessClient(_config.CardWriter);
        if (client.IsAvailable)
            _logger.Info($"✅ CardWriterTester.exe encontrado: {client.ExecutablePath}");
        else
            _logger.Warn($"CardWriterTester.exe NÃO encontrado em: {client.ExecutablePath} — operações falharão sem ele");
    }

    private void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        try
        {
            // Aguarda o arquivo estar completamente gravado
            Thread.Sleep(500);
            if (!File.Exists(e.FullPath)) return;

            string content = File.ReadAllText(e.FullPath).Trim();
            if (string.IsNullOrEmpty(content)) return;

            _logger.Info($"Arquivo detectado: {e.Name} — {content}");
            StatusChanged?.Invoke($"processando {e.Name}...");

            ProcessCommand(content, e.FullPath);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"Erro ao processar arquivo {e.Name}");
            StatusChanged?.Invoke($"monitorando {_config.WatchFolder}");
        }
    }

    private void ProcessCommand(string commandLine, string filePath)
    {
        try
        {
            var parts = commandLine.Split('|');
            if (parts.Length < 8)
            {
                _logger.Warn($"Formato inválido — {parts.Length} campos. Esperado: ≥8 (comando|hotel|quarto|cartão|checkin|checkout|flags|timeoutMs)");
                MoveProcessedFile(filePath, "INVALIDO", false);
                OperationCompleted?.Invoke($"Formato inválido ({parts.Length} campos)", false);
                StatusChanged?.Invoke($"monitorando {_config.WatchFolder}");
                return;
            }

            string comando  = parts[0].Trim().ToUpper();
            string hotel    = parts[1].Trim();
            string quarto   = parts[2].Trim();
            string cartao   = parts[3].Trim();
            string checkin  = parts[4].Trim();
            string checkout = parts[5].Trim();

            // Aceita 8 campos exatos ou variações legadas com campos extras
            int parsedTimeout;
            if (parts.Length == 8)
            {
                if (!int.TryParse(parts[7].Trim(), out parsedTimeout))
                    parsedTimeout = _config.DefaultTimeoutMs;
            }
            else
            {
                if (!int.TryParse(parts[^1].Trim(), out parsedTimeout))
                    parsedTimeout = _config.DefaultTimeoutMs;
            }

            _logger.Info($"Processando: {comando} — Hotel: {hotel} | Quarto: {quarto}");
            StatusChanged?.Invoke($"{comando} quarto {quarto}");

            var result = ExecuteCommandAsync(comando, quarto, checkin, checkout, parsedTimeout)
                             .GetAwaiter().GetResult();

            if (result.Success)
                _logger.Info($"✅ {comando} concluído — {result.Message}" +
                             (result.CardSnr != null ? $" | CardSnr: {result.CardSnr}" : ""));
            else
                _logger.Error($"❌ {comando} com erro — {result.Message}");

            MoveProcessedFile(filePath, comando, result.Success);
            OperationCompleted?.Invoke(
                $"{comando} quarto {quarto} — {(result.Success ? "✅ Sucesso" : $"❌ Falha: {result.Message}")}",
                result.Success);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Erro inesperado ao processar comando");
        }
        finally
        {
            StatusChanged?.Invoke($"monitorando {_config.WatchFolder}");
        }
    }

    private async Task<CardExecutionResult> ExecuteCommandAsync(
        string comando, string quarto, string checkin, string checkout, int timeoutMs)
    {
        var client = new CardWriterProcessClient(_config.CardWriter);

        switch (comando)
        {
            case "CHECKIN":
                return await client.CheckInAsync(quarto, checkin, checkout, timeoutMs);

            case "CHECKOUT":
                return await client.CheckOutAsync(timeoutMs);

            default:
                _logger.Warn($"Comando não reconhecido: {comando}");
                return new CardExecutionResult { Success = false, Message = $"Comando não reconhecido: {comando}" };
        }
    }

    private void MoveProcessedFile(string filePath, string comando, bool success)
    {
        try
        {
            string historyFolder = Path.Combine(_config.WatchFolder, "Historico");
            if (!Directory.Exists(historyFolder))
                Directory.CreateDirectory(historyFolder);

            string fileName  = Path.GetFileName(filePath);
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string status    = success ? "OK" : "ERRO";
            string newPath   = Path.Combine(historyFolder, $"{timestamp}_{comando}_{status}_{fileName}");

            File.Move(filePath, newPath);
            _logger.Info($"Arquivo movido para: {newPath}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Erro ao mover arquivo para Historico");
            try { File.Delete(filePath); } catch { }
        }
    }
}
