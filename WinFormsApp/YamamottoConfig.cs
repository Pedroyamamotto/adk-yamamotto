namespace WinFormsApp;

public class YamamottoConfig
{
    public string WatchFolder { get; set; } = @"C:\Integracao\Txts";
    public string LogFile { get; set; } = @"C:\Integracao\yamamotto.log";
    public int DefaultTimeoutMs { get; set; } = 3000;
    public CardWriterOptions CardWriter { get; set; } = new();
}

public class CardWriterOptions
{
    public string ExecutablePath { get; set; } = @"CardWriterTester-Demo\CardWriterTester.exe";
    public int CommandTimeoutSeconds { get; set; } = 220;
}
