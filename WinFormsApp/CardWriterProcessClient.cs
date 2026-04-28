using System.Diagnostics;
using System.Text.RegularExpressions;

namespace WinFormsApp;

/// <summary>
/// Chama CardWriterTester.exe como subprocesso para gravar/cancelar cartões RFID.
/// Mesma abordagem do CardOpsTrayAgent instalado em C:\Program Files (x86)\CardOps Agent\.
/// </summary>
public class CardWriterProcessClient
{
    private readonly string _executablePath;
    private readonly int _commandTimeoutSeconds;

    public CardWriterProcessClient(CardWriterOptions options)
    {
        // Caminho relativo ao executável principal
        string baseDir = Path.GetDirectoryName(Environment.ProcessPath)
                         ?? AppContext.BaseDirectory;
        _executablePath = Path.GetFullPath(
            Path.Combine(baseDir, options.ExecutablePath));
        _commandTimeoutSeconds = Math.Max(30, options.CommandTimeoutSeconds);
    }

    public string ExecutablePath => _executablePath;
    public bool IsAvailable => File.Exists(_executablePath);

    /// <summary>
    /// Executa CHECKIN: CardWriterTester.exe start --room "101" --checkin "2025-09-29 14:00:00"
    ///                                             --checkout "2025-09-30 12:00:00" --waitms 3000
    /// </summary>
    public async Task<CardExecutionResult> CheckInAsync(
        string quarto, string checkin, string checkout, int waitMs,
        CancellationToken ct = default)
    {
        // Garante formato yyyy-MM-dd HH:mm:ss
        string ci = NormalizeDateTime(checkin);
        string co = NormalizeDateTime(checkout);

        string args = $"start --room \"{quarto}\" --checkin \"{ci}\" --checkout \"{co}\" --waitms {waitMs}";
        return await RunAsync(args, ct);
    }

    /// <summary>
    /// Executa CHECKOUT: CardWriterTester.exe checkout
    /// </summary>
    public async Task<CardExecutionResult> CheckOutAsync(int waitMs, CancellationToken ct = default)
    {
        return await RunAsync("checkout", ct);
    }

    // ── Internos ────────────────────────────────────────────────────────────

    private async Task<CardExecutionResult> RunAsync(string args, CancellationToken ct)
    {
        if (!IsAvailable)
        {
            return new CardExecutionResult
            {
                Success = false,
                Message = $"CardWriterTester.exe não encontrado em: {_executablePath}"
            };
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName               = _executablePath,
                Arguments              = args,
                WorkingDirectory       = Path.GetDirectoryName(_executablePath)!,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            };

            using var process = Process.Start(startInfo);
            if (process is null)
                return new CardExecutionResult { Success = false, Message = "Falha ao iniciar CardWriterTester.exe." };

            var stdOut = new List<string>();
            var stdErr = new List<string>();

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(_commandTimeoutSeconds));

            var outTask = ReadLinesAsync(process.StandardOutput, stdOut, cts.Token);
            var errTask = ReadLinesAsync(process.StandardError,  stdErr, cts.Token);

            await process.WaitForExitAsync(cts.Token);
            await Task.WhenAll(outTask, errTask);

            string? cardSnr  = ExtractCardSnr(stdOut);
            bool    success  = process.ExitCode == 0;
            string  outTail  = string.Join(" | ", stdOut.TakeLast(6));
            string  errTail  = string.Join(" | ", stdErr.TakeLast(4));

            return new CardExecutionResult
            {
                Success  = success,
                CardSnr  = cardSnr,
                Message  = success
                    ? (string.IsNullOrWhiteSpace(outTail) ? "Operação concluída." : outTail)
                    : $"CardWriter falhou (exit={process.ExitCode}). {errTail} {outTail}".Trim()
            };
        }
        catch (OperationCanceledException)
        {
            return new CardExecutionResult
            {
                Success = false,
                Message = $"Timeout aguardando cartão ({_commandTimeoutSeconds}s)."
            };
        }
        catch (Exception ex)
        {
            return new CardExecutionResult
            {
                Success = false,
                Message = $"Erro ao executar CardWriterTester.exe: {ex.Message}"
            };
        }
    }

    private static async Task ReadLinesAsync(StreamReader reader, List<string> target, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line is null) break;
            target.Add(line);
        }
    }

    private static string? ExtractCardSnr(List<string> output)
    {
        var line = output.FirstOrDefault(l =>
            l.Contains("CardSnr:", StringComparison.OrdinalIgnoreCase) ||
            l.Contains("Card SNR:", StringComparison.OrdinalIgnoreCase) ||
            l.Contains("SNR:", StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(line)) return null;
        var m = Regex.Match(line, @"(?:CardSnr|Card\s+SNR|SNR)\s*:\s*(\w+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : null;
    }

    /// <summary>
    /// Garante que datas como "2025-09-29 14:00" virem "2025-09-29 14:00:00"
    /// </summary>
    private static string NormalizeDateTime(string dt)
    {
        if (string.IsNullOrWhiteSpace(dt)) return dt;
        // Se já tem segundos (19 chars), retorna como está
        if (dt.Trim().Length >= 19) return dt.Trim();
        // Senão, adiciona :00
        return dt.Trim() + ":00";
    }
}

public class CardExecutionResult
{
    public bool    Success  { get; set; }
    public string  Message  { get; set; } = "";
    public string? CardSnr  { get; set; }
}
