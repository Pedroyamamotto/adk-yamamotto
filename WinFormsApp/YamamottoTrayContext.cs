using System.Text.Json;

namespace WinFormsApp;

/// <summary>
/// ApplicationContext principal do Yamamotto ADK.
/// Gerencia o ícone da bandeja e coordena o monitoramento de arquivos TXT.
/// </summary>
public class YamamottoTrayContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _statusItem;
    private readonly FileLogger _logger;
    private TxtFolderMonitor _monitor;
    private YamamottoConfig _config;
    private readonly string _configPath;
    private readonly SynchronizationContext _uiContext;
    private MainDashboardForm? _dashboard;

    public YamamottoTrayContext(YamamottoConfig config, FileLogger logger, string configPath)
    {
        _config     = config;
        _logger     = logger;
        _configPath = configPath;
        _uiContext  = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _monitor = new TxtFolderMonitor(_config, _logger);
        _monitor.StatusChanged      += OnStatusChanged;
        _monitor.OperationCompleted += OnOperationCompleted;

        // ── Menu da bandeja ───────────────────────────────────────────────────
        var menu = new ContextMenuStrip();
        _statusItem = new ToolStripMenuItem("Status: iniciando") { Enabled = false };
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Painel de controle",       null, (_, _) => OpenDashboard());
        menu.Items.Add("Reiniciar monitoramento",  null, (_, _) => RestartMonitor());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => ExitApp());

        _notifyIcon = new NotifyIcon
        {
            Icon             = AppIconProvider.GetAppIcon(),
            Visible          = true,
            Text             = "Yamamotto ADK",
            ContextMenuStrip = menu
        };

        _notifyIcon.DoubleClick += (_, _) => OpenDashboard();

        _monitor.Start();

        _notifyIcon.ShowBalloonTip(
            3000, "Yamamotto ADK",
            $"Agente ativo — monitorando {_config.WatchFolder}",
            ToolTipIcon.Info);
    }

    // ── Eventos do monitor ────────────────────────────────────────────────────

    private void OnStatusChanged(string status)
    {
        _uiContext.Post(_ => _statusItem.Text = $"Status: {status}", null);
    }

    private void OnOperationCompleted(string message, bool success)
    {
        _uiContext.Post(_ =>
        {
            _dashboard?.NotifyOperationCompleted(message, success);

            _notifyIcon.ShowBalloonTip(
                5000,
                success ? "Yamamotto ADK — Sucesso" : "Yamamotto ADK — Falha",
                message,
                success ? ToolTipIcon.Info : ToolTipIcon.Error);
        }, null);
    }

    // ── Ações do menu ─────────────────────────────────────────────────────────

    private void OpenDashboard()
    {
        if (_dashboard is not null && !_dashboard.IsDisposed)
        {
            _dashboard.BringToFront();
            _dashboard.WindowState = FormWindowState.Normal;
            _dashboard.Activate();
            return;
        }

        _dashboard = new MainDashboardForm(_logger, _config, _configPath, RestartMonitor);
        _dashboard.FormClosed += (_, _) => _dashboard = null;
        _dashboard.Show();
    }

    private void RestartMonitor()
    {
        _config = LoadConfig(_configPath);
        _monitor.Restart(_config);
        _notifyIcon.ShowBalloonTip(2500, "Yamamotto ADK", "Monitoramento reiniciado.", ToolTipIcon.Info);
    }

    private void ExitApp()
    {
        _monitor.Stop();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        ExitThread();
    }

    // ── Utilitário de config ──────────────────────────────────────────────────

    public static YamamottoConfig LoadConfig(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<YamamottoConfig>(json) ?? new YamamottoConfig();
        }
        catch
        {
            return new YamamottoConfig();
        }
    }
}
