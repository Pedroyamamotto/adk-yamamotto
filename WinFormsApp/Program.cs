using System.Text.Json;

namespace WinFormsApp
{
    internal static class Program
    {
        private static Mutex? mutex = null;
        private const string MUTEX_NAME = "YamamottoADK_SingleInstance";

        [STAThread]
        static void Main()
        {
            bool createdNew;
            mutex = new Mutex(true, MUTEX_NAME, out createdNew);

            if (!createdNew)
            {
                MessageBox.Show(
                    "Yamamotto ADK já está sendo executado.\nVerifique o ícone na bandeja do sistema.",
                    "Yamamotto ADK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                ApplicationConfiguration.Initialize();

                string configPath = EnsureConfigFile();
                var config = YamamottoTrayContext.LoadConfig(configPath);
                var logger = new FileLogger(config.LogFile);
                var context = new YamamottoTrayContext(config, logger, configPath);
                Application.Run(context);
            }
            finally
            {
                mutex?.ReleaseMutex();
                mutex?.Dispose();
            }
        }

        private static string EnsureConfigFile()
        {
            // Usa o diretório do executável (funciona em single-file publish)
            string exeDir = Path.GetDirectoryName(Environment.ProcessPath)
                            ?? AppContext.BaseDirectory;
            string path = Path.Combine(exeDir, "appsettings.json");

            if (!File.Exists(path))
            {
                var defaults = new YamamottoConfig();
                File.WriteAllText(path,
                    JsonSerializer.Serialize(defaults, new JsonSerializerOptions { WriteIndented = true }));
            }

            return path;
        }
    }
}
