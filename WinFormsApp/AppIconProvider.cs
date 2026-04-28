namespace WinFormsApp;

internal static class AppIconProvider
{
    private static Icon? _cached;

    public static Icon GetAppIcon()
    {
        if (_cached is not null) return _cached;

        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "yamamotto.ico"),
            Path.Combine(AppContext.BaseDirectory, "yamamoto.ico"),
            Path.Combine(Path.GetDirectoryName(Environment.ProcessPath) ?? "", "yamamotto.ico"),
            Path.Combine(Path.GetDirectoryName(Environment.ProcessPath) ?? "", "yamamoto.ico"),
        };

        foreach (var path in candidates)
        {
            try
            {
                if (File.Exists(path))
                {
                    _cached = new Icon(path);
                    return _cached;
                }
            }
            catch { }
        }

        _cached = SystemIcons.Application;
        return _cached;
    }
}
