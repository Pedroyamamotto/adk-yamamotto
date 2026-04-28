namespace WinFormsApp;

public class FileLogger
{
    private readonly string _logFilePath;
    private readonly object _sync = new();

    public FileLogger(string logFilePath)
    {
        _logFilePath = logFilePath;
        string? dir = Path.GetDirectoryName(logFilePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
    }

    public string LogFilePath => _logFilePath;

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message) => Write("ERROR", message);
    public void Error(Exception ex, string message) => Write("ERROR", $"{message} | {ex.Message}");

    private void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        lock (_sync)
        {
            try { File.AppendAllLines(_logFilePath, new[] { line }); }
            catch { /* silencioso */ }
        }
    }
}
