using System.Text.Json;

namespace WinFormsApp;

/// <summary>
/// Dashboard principal do Yamamotto ADK — replica o painel do CardOpsTrayAgent
/// com abas Logs / Configuração / Teste adaptadas para o fluxo de arquivos TXT.
/// </summary>
public class MainDashboardForm : Form
{
    private readonly FileLogger _logger;
    private YamamottoConfig _config;
    private readonly string _configPath;
    private readonly Action _restartMonitor;

    // Logs
    private RichTextBox _logBox = null!;
    private System.Windows.Forms.Timer _logRefreshTimer = null!;
    private long _lastLogSize = -1;

    // Config
    private TextBox _txtWatchFolder = null!;
    private TextBox _txtLogFile = null!;
    private TextBox _txtCardWriterExe = null!;
    private NumericUpDown _numTimeout = null!;
    private NumericUpDown _numCardWriterTimeout = null!;
    private Label _lblSaveStatus = null!;

    // Teste
    private ComboBox _cboOperation = null!;
    private TextBox _txtRoom = null!;
    private TextBox _txtCard = null!;
    private DateTimePicker _dtpCheckIn = null!;
    private DateTimePicker _dtpCheckOut = null!;
    private RichTextBox _testResult = null!;

    public MainDashboardForm(FileLogger logger, YamamottoConfig config, string configPath, Action restartMonitor)
    {
        _logger         = logger;
        _config         = config;
        _configPath     = configPath;
        _restartMonitor = restartMonitor;

        InitializeComponent();
        LoadSettings();
        RefreshLogs(force: true);
    }

    public void NotifyOperationCompleted(string message, bool success)
    {
        if (InvokeRequired) { BeginInvoke(() => NotifyOperationCompleted(message, success)); return; }
        RefreshLogs(force: true);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // INICIALIZAÇÃO DO FORMULÁRIO
    // ═════════════════════════════════════════════════════════════════════════
    private void InitializeComponent()
    {
        Text             = "Yamamotto ADK — Painel de Controle";
        Width            = 780;
        Height           = 580;
        MinimumSize      = new Size(780, 560);
        StartPosition    = FormStartPosition.CenterScreen;
        Icon             = AppIconProvider.GetAppIcon();
        Font             = new Font("Segoe UI", 9);
        BackColor        = Color.FromArgb(245, 245, 245);

        // ── Header azul ───────────────────────────────────────────────────────
        var header = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 52,
            BackColor = Color.FromArgb(0, 84, 166)
        };

        header.Controls.Add(new Label
        {
            Text      = "Yamamotto ADK",
            Font      = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.White,
            Left = 16, Top = 10, Width = 300, Height = 32
        });

        header.Controls.Add(new Label
        {
            Text      = "v1.0.0",
            Font      = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(180, 210, 255),
            Left = 188, Top = 18, Width = 60, Height = 20
        });

        // ── Tab control ───────────────────────────────────────────────────────
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9)
        };

        tabs.TabPages.Add(BuildLogsTab());
        tabs.TabPages.Add(BuildConfigTab());
        tabs.TabPages.Add(BuildTestTab());

        Controls.Add(tabs);
        Controls.Add(header);

        // ── Timer de atualização dos logs ─────────────────────────────────────
        _logRefreshTimer = new System.Windows.Forms.Timer { Interval = 2000 };
        _logRefreshTimer.Tick += (_, _) => RefreshLogs();
        _logRefreshTimer.Start();

        FormClosed += (_, _) => _logRefreshTimer.Stop();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // ABA: LOGS
    // ═════════════════════════════════════════════════════════════════════════
    private TabPage BuildLogsTab()
    {
        var page = new TabPage("  📋  Logs  ");

        var toolbar = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 40,
            Padding   = new Padding(8, 6, 8, 0),
            BackColor = Color.FromArgb(235, 235, 235)
        };

        Button MakeBtn(string text, int left, Color? bg = null)
        {
            var b = new Button
            {
                Text      = text,
                Left      = left,
                Top       = 5,
                Width     = 110,
                Height    = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg ?? Color.White,
                ForeColor = bg.HasValue ? Color.White : Color.Black,
                Cursor    = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            return b;
        }

        var btnRefresh = MakeBtn("↻  Atualizar", 8);
        btnRefresh.Click += (_, _) => RefreshLogs(force: true);

        var btnCopy = MakeBtn("⎘  Copiar tudo", 126);
        btnCopy.Click += (_, _) =>
        {
            if (_logBox.Text.Length > 0)
            {
                Clipboard.SetText(_logBox.Text);
                btnCopy.Text = "✓  Copiado!";
                Task.Delay(1500).ContinueWith(_ => BeginInvoke(() => btnCopy.Text = "⎘  Copiar tudo"));
            }
        };

        var btnClear = MakeBtn("🗑  Limpar log", 244, Color.FromArgb(180, 60, 60));
        btnClear.Click += (_, _) =>
        {
            if (MessageBox.Show("Apagar o arquivo de log?", "Yamamotto ADK",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                File.WriteAllText(_logger.LogFilePath, "");
                _logBox.Clear();
                _lastLogSize = 0;
            }
        };

        toolbar.Controls.AddRange(new Control[] { btnRefresh, btnCopy, btnClear });

        _logBox = new RichTextBox
        {
            Dock        = DockStyle.Fill,
            ReadOnly    = true,
            BackColor   = Color.FromArgb(15, 17, 22),
            ForeColor   = Color.FromArgb(200, 200, 200),
            Font        = new Font("Consolas", 9),
            ScrollBars  = RichTextBoxScrollBars.Both,
            WordWrap    = false,
            BorderStyle = BorderStyle.None
        };

        page.Controls.Add(_logBox);
        page.Controls.Add(toolbar);
        return page;
    }

    private void RefreshLogs(bool force = false)
    {
        if (!File.Exists(_logger.LogFilePath))
        {
            string? dir = Path.GetDirectoryName(_logger.LogFilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_logger.LogFilePath, "");
        }

        try
        {
            var fi = new FileInfo(_logger.LogFilePath);
            if (!force && fi.Length == _lastLogSize) return;
            _lastLogSize = fi.Length;

            var last300 = File.ReadAllLines(_logger.LogFilePath).TakeLast(300).ToArray();

            _logBox.SuspendLayout();
            _logBox.Clear();

            foreach (var line in last300)
            {
                var color = line.Contains("[ERROR]") || line.Contains("❌") ? Color.FromArgb(255, 90, 90)
                          : line.Contains("[WARN]")                         ? Color.FromArgb(255, 185, 0)
                          : line.Contains("✅")                              ? Color.FromArgb(80, 210, 120)
                          : Color.FromArgb(190, 190, 190);

                _logBox.SelectionStart  = _logBox.TextLength;
                _logBox.SelectionLength = 0;
                _logBox.SelectionColor  = color;
                _logBox.AppendText(line + "\n");
            }

            _logBox.ResumeLayout();
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }
        catch { /* arquivo brevemente bloqueado */ }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // ABA: CONFIGURAÇÃO
    // ═════════════════════════════════════════════════════════════════════════
    private TabPage BuildConfigTab()
    {
        var page   = new TabPage("  ⚙️  Configuração  ");
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        int y = 20;

        void AddRow(string label, Control ctrl)
        {
            scroll.Controls.Add(new Label
            {
                Text      = label,
                Left = 20, Top = y + 3, Width = 170, Height = 22,
                TextAlign = ContentAlignment.MiddleRight,
                Font      = new Font("Segoe UI", 9, FontStyle.Bold)
            });
            ctrl.Left = 198; ctrl.Top = y; ctrl.Height = 28;
            scroll.Controls.Add(ctrl);
            y += 40;
        }

        void AddSep(string text)
        {
            y += 4;
            scroll.Controls.Add(new Label
            {
                Text      = "— " + text,
                Left = 20, Top = y, Width = 500, Height = 22,
                ForeColor = Color.FromArgb(0, 84, 166),
                Font      = new Font("Segoe UI", 9, FontStyle.Bold | FontStyle.Italic)
            });
            y += 28;
        }

        AddSep("Pastas e Arquivos");

        _txtWatchFolder = new TextBox { Width = 460 };
        AddRow("Pasta monitorada:", _txtWatchFolder);

        _txtLogFile = new TextBox { Width = 460 };
        AddRow("Arquivo de log:", _txtLogFile);

        AddSep("CardWriterTester (gravação de cartão)");

        _txtCardWriterExe = new TextBox { Width = 460 };
        AddRow("Caminho do .exe:", _txtCardWriterExe);

        scroll.Controls.Add(new Label
        {
            Text      = @"Relativo ao executável, ex: CardWriterTester-Demo\CardWriterTester.exe",
            Left = 198, Top = y - 8, Width = 460, Height = 18,
            ForeColor = Color.Gray, Font = new Font("Segoe UI", 8)
        });
        y += 4;

        _numCardWriterTimeout = new NumericUpDown
            { Width = 120, Minimum = 30, Maximum = 600, Value = 220 };
        AddRow("Timeout CardWriter (s):", _numCardWriterTimeout);

        AddSep("Operação");

        _numTimeout = new NumericUpDown
            { Width = 120, Minimum = 1000, Maximum = 30000, Value = 3000, Increment = 500 };
        AddRow("Timeout padrão TXT (ms):", _numTimeout);

        y += 16;

        var btnSave = new Button
        {
            Text      = "💾   Salvar e reiniciar monitoramento",
            Left = 198, Top = y, Width = 310, Height = 36,
            BackColor = Color.FromArgb(0, 120, 212),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand,
            Font      = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (_, _) => SaveSettings(btnSave);
        scroll.Controls.Add(btnSave);
        y += 48;

        _lblSaveStatus = new Label
        {
            Left = 198, Top = y, Width = 400, Height = 22,
            ForeColor = Color.Green,
            Font      = new Font("Segoe UI", 9, FontStyle.Italic)
        };
        scroll.Controls.Add(_lblSaveStatus);

        page.Controls.Add(scroll);
        return page;
    }

    private void LoadSettings()
    {
        _txtWatchFolder.Text = _config.WatchFolder;
        _txtLogFile.Text     = _config.LogFile;
        _numTimeout.Value    = Math.Clamp(_config.DefaultTimeoutMs, 1000, 30000);
        _txtCardWriterExe.Text      = _config.CardWriter.ExecutablePath;
        _numCardWriterTimeout.Value = Math.Clamp(_config.CardWriter.CommandTimeoutSeconds, 30, 600);
    }

    private void SaveSettings(Button btnSave)
    {
        btnSave.Enabled = false;
        btnSave.Text    = "Salvando...";
        _lblSaveStatus.Text = "";

        try
        {
            _config = new YamamottoConfig
            {
                WatchFolder      = _txtWatchFolder.Text.Trim(),
                LogFile          = _txtLogFile.Text.Trim(),
                DefaultTimeoutMs = (int)_numTimeout.Value,
                CardWriter       = new CardWriterOptions
                {
                    ExecutablePath        = _txtCardWriterExe.Text.Trim(),
                    CommandTimeoutSeconds = (int)_numCardWriterTimeout.Value
                }
            };

            var json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_configPath, json);

            _lblSaveStatus.ForeColor = Color.Green;
            _lblSaveStatus.Text = "✅  Salvo! Reiniciando monitoramento...";

            _restartMonitor();

            _lblSaveStatus.Text = "✅  Monitoramento reiniciado com as novas configurações.";
        }
        catch (Exception ex)
        {
            _lblSaveStatus.ForeColor = Color.Red;
            _lblSaveStatus.Text = $"❌  Erro: {ex.Message}";
        }
        finally
        {
            btnSave.Enabled = true;
            btnSave.Text    = "💾   Salvar e reiniciar monitoramento";
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // ABA: TESTE
    // ═════════════════════════════════════════════════════════════════════════
    private TabPage BuildTestTab()
    {
        var page  = new TabPage("  🧪  Teste  ");
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        int y = 20;

        void AddRow(string label, Control ctrl, int ctrlWidth = 220)
        {
            panel.Controls.Add(new Label
            {
                Text      = label,
                Left = 20, Top = y + 3, Width = 150, Height = 22,
                TextAlign = ContentAlignment.MiddleRight,
                Font      = new Font("Segoe UI", 9, FontStyle.Bold)
            });
            ctrl.Left = 178; ctrl.Top = y; ctrl.Width = ctrlWidth; ctrl.Height = 28;
            panel.Controls.Add(ctrl);
            y += 40;
        }

        void AddSep(string text)
        {
            y += 4;
            panel.Controls.Add(new Label
            {
                Text      = "— " + text,
                Left = 20, Top = y, Width = 500, Height = 22,
                ForeColor = Color.FromArgb(0, 84, 166),
                Font      = new Font("Segoe UI", 9, FontStyle.Bold | FontStyle.Italic)
            });
            y += 28;
        }

        AddSep("Parâmetros da operação");

        _cboOperation = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _cboOperation.Items.AddRange(new[] { "CHECKIN  (emitir cartão)", "CHECKOUT  (encerrar cartão)" });
        _cboOperation.SelectedIndex = 0;
        AddRow("Operação:", _cboOperation, 260);

        _txtRoom = new TextBox { Text = "101" };
        AddRow("Quarto:", _txtRoom, 120);

        _txtCard = new TextBox { Text = "123456" };
        AddRow("Cartão (CHECKOUT):", _txtCard, 180);

        _dtpCheckIn = new DateTimePicker
        {
            Format       = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            ShowUpDown   = true,
            Value        = DateTime.Now
        };
        AddRow("Check-in:", _dtpCheckIn, 190);

        _dtpCheckOut = new DateTimePicker
        {
            Format       = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            ShowUpDown   = true,
            Value        = DateTime.Now.AddDays(2)
        };
        AddRow("Check-out:", _dtpCheckOut, 190);

        // Ocultar datas no CHECKOUT
        _cboOperation.SelectedIndexChanged += (_, _) =>
        {
            bool isCheckout = _cboOperation.SelectedIndex == 1;
            _dtpCheckIn.Visible  = !isCheckout;
            _dtpCheckOut.Visible = !isCheckout;
        };

        y += 8;

        var btnTest = new Button
        {
            Text      = "▶   Criar arquivo .txt de teste na pasta",
            Left = 178, Top = y, Width = 300, Height = 36,
            BackColor = Color.FromArgb(40, 167, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand,
            Font      = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        btnTest.FlatAppearance.BorderSize = 0;
        btnTest.Click += (_, _) => SendTestFile();
        panel.Controls.Add(btnTest);
        y += 50;

        panel.Controls.Add(new Label
        {
            Text = "Resultado:",
            Left = 20, Top = y, Width = 200, Height = 22,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        });
        y += 24;

        _testResult = new RichTextBox
        {
            Left        = 20,
            Top         = y,
            Width       = 710,
            Height      = 160,
            ReadOnly    = true,
            BackColor   = Color.FromArgb(15, 17, 22),
            ForeColor   = Color.FromArgb(180, 230, 180),
            Font        = new Font("Consolas", 9),
            ScrollBars  = RichTextBoxScrollBars.Vertical,
            Text        = "Aguardando envio de teste..."
        };
        panel.Controls.Add(_testResult);

        panel.Controls.Add(new Label
        {
            Text      = "O agente detectará e processará o arquivo automaticamente. Verifique a aba Logs.",
            Left = 20, Top = y + 165, Width = 700, Height = 20,
            ForeColor = Color.Gray,
            Font      = new Font("Segoe UI", 8)
        });

        page.Controls.Add(panel);
        return page;
    }

    private void SendTestFile()
    {
        try
        {
            bool   isCheckout = _cboOperation.SelectedIndex == 1;
            string op         = isCheckout ? "CHECKOUT" : "CHECKIN";
            string quarto     = _txtRoom.Text.Trim();
            string cartao     = _txtCard.Text.Trim();
            string checkin    = _dtpCheckIn.Value.ToString("yyyy-MM-dd HH:mm");
            string checkout   = _dtpCheckOut.Value.ToString("yyyy-MM-dd HH:mm");
            int    timeout    = _config.DefaultTimeoutMs;

            string line = isCheckout
                ? $"CHECKOUT|HOTEL001|{quarto}|{cartao}||||0|{timeout}"
                : $"CHECKIN|HOTEL001|{quarto}|{cartao}|{checkin}|{checkout}|0|{timeout}";

            string watchFolder = _config.WatchFolder;
            if (!Directory.Exists(watchFolder))
                Directory.CreateDirectory(watchFolder);

            string fileName = $"teste_{op.ToLower()}_{quarto}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            string filePath = Path.Combine(watchFolder, fileName);
            File.WriteAllText(filePath, line);

            _testResult.ForeColor = Color.FromArgb(80, 210, 120);
            _testResult.Text =
                $"✅ Arquivo criado: {fileName}\n\nConteúdo:\n{line}\n\n" +
                $"Pasta: {watchFolder}\n\n" +
                "O agente processará automaticamente. Verifique a aba Logs para o resultado.";
        }
        catch (Exception ex)
        {
            _testResult.ForeColor = Color.FromArgb(255, 90, 90);
            _testResult.Text = $"❌ Erro ao criar arquivo: {ex.Message}";
        }
    }
}
