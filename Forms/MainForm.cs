using VerificationPromptsApp.Models;
using VerificationPromptsApp.Services;

namespace VerificationPromptsApp.Forms;

public class MainForm : Form
{
    // ── Services ─────────────────────────────────────────────────────────────
    private readonly ConfigService       _configService = new();
    private readonly SqlGeneratorService _sqlGenerator  = new();
    private readonly DatabaseService     _dbService     = new();

    // ── State ─────────────────────────────────────────────────────────────────
    private AppSettings _settings       = new();
    private bool        _suppressEvents = false;

    private static readonly string[] AllPrompts =
        { "Product", "Source", "Destination", "Customer", "Driver", "PO", "Route", "TruckCompany" };

    // ── Controls ──────────────────────────────────────────────────────────────
    private ListBox      lstAvailable    = null!;
    private Button       btnAddPrompt    = null!;
    private DataGridView dgvActive       = null!;
    private Button       btnMoveUp       = null!;
    private Button       btnMoveDown     = null!;
    private Button       btnRemovePrompt = null!;
    private Button       btnPreview      = null!;
    private Button       btnApply        = null!;
    private ToolStripStatusLabel lblStatus = null!;

    // ─────────────────────────────────────────────────────────────────────────
    public MainForm()
    {
        BuildUi();
        LoadSettings();
    }

    // ── UI Construction ───────────────────────────────────────────────────────
    private void BuildUi()
    {
        Text          = "Verification Prompt Configurator";
        Size          = new Size(820, 620);
        MinimumSize   = new Size(640, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font          = new Font("Segoe UI", 9.5f);

        // Menu
        var menu     = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("&File");
        fileMenu.DropDownItems.Add("&Connection Settings…", null, (_, _) => ShowConnectionSettings());
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        var saveItem = new ToolStripMenuItem("&Save Configuration", null, (_, _) => SaveSettings())
            { ShortcutKeys = Keys.Control | Keys.S };
        fileMenu.DropDownItems.Add(saveItem);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("E&xit", null, (_, _) => Close());
        menu.Items.Add(fileMenu);
        Controls.Add(menu);
        MainMenuStrip = menu;

        // Status bar
        var statusStrip = new StatusStrip();
        lblStatus = new ToolStripStatusLabel("Ready") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        statusStrip.Items.Add(lblStatus);
        Controls.Add(statusStrip);

        // Outer layout: prompt area + bottom bar
        var outer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(10)
        };
        outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        Controls.Add(outer);
        outer.BringToFront();

        // Split: available prompts | active prompts
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        outer.Controls.Add(split, 0, 0);

        var leftPanel  = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 4, 0) };
        var rightPanel = new Panel { Dock = DockStyle.Fill };
        split.Controls.Add(leftPanel,  0, 0);
        split.Controls.Add(rightPanel, 1, 0);

        BuildAvailablePanel(leftPanel);
        BuildActivePanel(rightPanel);

        // Bottom bar
        var bottomBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 4, 0, 0)
        };

        btnApply = new Button
        {
            Text      = "▶  Apply to Database",
            Width     = 175, Height = 36,
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI", 10, FontStyle.Bold),
            Enabled   = false
        };
        btnApply.FlatAppearance.BorderSize = 0;
        btnApply.Click += async (_, _) => await ApplyToDatabase();

        btnPreview = new Button { Text = "Preview SQL", Width = 115, Height = 36, Enabled = false };
        btnPreview.Click += (_, _) => PreviewSql();

        bottomBar.Controls.AddRange(new Control[] { btnApply, btnPreview });
        outer.Controls.Add(bottomBar, 0, 1);

        FormClosing += (_, _) => SaveSettings();
    }

    private void BuildAvailablePanel(Panel panel)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(2)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        panel.Controls.Add(layout);

        layout.Controls.Add(new Label
        {
            Text = "Available Prompts:", Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        lstAvailable = new ListBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10.5f) };
        lstAvailable.DoubleClick += (_, _) => AddPrompt();
        lstAvailable.SelectedIndexChanged += (_, _) =>
            btnAddPrompt.Enabled = lstAvailable.SelectedIndex >= 0;
        layout.Controls.Add(lstAvailable, 0, 1);

        btnAddPrompt = new Button { Text = "Add to Active List  →", Dock = DockStyle.Fill, Enabled = false };
        btnAddPrompt.Click += (_, _) => AddPrompt();
        layout.Controls.Add(btnAddPrompt, 0, 2);
    }

    private void BuildActivePanel(Panel panel)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(2)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        panel.Controls.Add(layout);

        layout.Controls.Add(new Label
        {
            Text = "Active Prompts  (in order):", Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        dgvActive = BuildActiveGrid();
        layout.Controls.Add(dgvActive, 0, 1);

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 2, 0, 0)
        };

        btnMoveUp = new Button { Text = "▲  Up", Width = 80, Height = 28, Enabled = false };
        btnMoveUp.Click += (_, _) => MovePrompt(-1);

        btnMoveDown = new Button { Text = "▼  Down", Width = 84, Height = 28, Enabled = false };
        btnMoveDown.Click += (_, _) => MovePrompt(1);

        btnRemovePrompt = new Button
        {
            Text = "✕  Remove", Width = 90, Height = 28,
            ForeColor = Color.DarkRed, Enabled = false
        };
        btnRemovePrompt.Click += (_, _) => RemovePrompt();

        btnBar.Controls.AddRange(new Control[] { btnMoveUp, btnMoveDown, btnRemovePrompt });
        layout.Controls.Add(btnBar, 0, 2);
    }

    private DataGridView BuildActiveGrid()
    {
        var dgv = new DataGridView
        {
            Dock                        = DockStyle.Fill,
            AllowUserToAddRows          = false,
            AllowUserToDeleteRows       = false,
            AllowUserToOrderColumns     = false,
            RowHeadersVisible           = false,
            SelectionMode               = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect                 = false,
            AutoSizeColumnsMode         = DataGridViewAutoSizeColumnsMode.Fill,
            Font                        = new Font("Segoe UI", 9.5f),
            EditMode                    = DataGridViewEditMode.EditOnEnter,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight         = 28,
        };
        dgv.RowTemplate.Height = 26;

        dgv.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name       = "colName",
            HeaderText = "Prompt",
            ReadOnly   = true,
            FillWeight = 22,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(245, 245, 250)
            }
        });

        var typeCol = new DataGridViewComboBoxColumn
        {
            Name       = "colType",
            HeaderText = "Prompt Type",
            FillWeight = 40,
            DisplayStyleForCurrentCellOnly = true,
            ToolTipText = "1=Alpha (free text)  2=Numeric (number)  3=List (select from table)"
        };
        typeCol.Items.AddRange(
            "1 – Alpha  (free-text entry)",
            "2 – Numeric  (number entry)",
            "3 – List  (select from table)");
        dgv.Columns.Add(typeCol);

        dgv.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name       = "colDisplayText",
            HeaderText = "Display Text  (shown to user)",
            FillWeight = 38
        });

        dgv.SelectionChanged             += DgvActive_SelectionChanged;
        dgv.CellValueChanged             += DgvActive_CellValueChanged;
        dgv.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (dgv.IsCurrentCellDirty)
                dgv.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        dgv.DataError += (_, e) => e.Cancel = true;

        return dgv;
    }

    // ── Load / Save ───────────────────────────────────────────────────────────
    private void LoadSettings()
    {
        _settings = _configService.Load();
        RefreshPromptPanels();
        UpdateActionButtons();
    }

    private void SaveSettings()
    {
        _configService.Save(_settings);
        SetStatus("Configuration saved.");
    }

    // ── Prompt Panels ─────────────────────────────────────────────────────────
    private void RefreshPromptPanels()
    {
        _suppressEvents = true;
        lstAvailable.Items.Clear();
        dgvActive.Rows.Clear();
        _suppressEvents = false;

        var activeNames = _settings.Prompts.Select(p => p.PromptName).ToHashSet();
        foreach (var name in AllPrompts)
            if (!activeNames.Contains(name))
                lstAvailable.Items.Add(name);

        _suppressEvents = true;
        foreach (var p in _settings.Prompts)
            AddGridRow(p);
        _suppressEvents = false;
    }

    private void AddGridRow(PromptConfig prompt)
    {
        int row = dgvActive.Rows.Add();
        dgvActive.Rows[row].Cells["colName"].Value        = prompt.PromptName;
        dgvActive.Rows[row].Cells["colType"].Value        = TypeLabel(prompt.PromptType);
        dgvActive.Rows[row].Cells["colDisplayText"].Value = prompt.DisplayText;
    }

    private void AddPrompt()
    {
        if (lstAvailable.SelectedIndex < 0) return;

        var name   = lstAvailable.SelectedItem!.ToString()!;
        var prompt = new PromptConfig
        {
            PromptName  = name,
            PromptType  = 3,
            DisplayText = DefaultDisplayText(name)
        };

        _settings.Prompts.Add(prompt);
        lstAvailable.Items.RemoveAt(lstAvailable.SelectedIndex);

        _suppressEvents = true;
        AddGridRow(prompt);
        _suppressEvents = false;

        dgvActive.ClearSelection();
        dgvActive.Rows[dgvActive.Rows.Count - 1].Selected = true;
        UpdateActionButtons();
    }

    private void RemovePrompt()
    {
        if (dgvActive.SelectedRows.Count == 0) return;

        int idx  = dgvActive.SelectedRows[0].Index;
        var name = dgvActive.Rows[idx].Cells["colName"].Value?.ToString()!;

        _settings.Prompts.RemoveAt(idx);

        _suppressEvents = true;
        dgvActive.Rows.RemoveAt(idx);
        _suppressEvents = false;

        lstAvailable.Items.Add(name);

        if (dgvActive.Rows.Count > 0)
            dgvActive.Rows[Math.Min(idx, dgvActive.Rows.Count - 1)].Selected = true;

        UpdateActionButtons();
    }

    private void MovePrompt(int direction)
    {
        if (dgvActive.SelectedRows.Count == 0) return;

        int idx    = dgvActive.SelectedRows[0].Index;
        int newIdx = idx + direction;
        if (newIdx < 0 || newIdx >= _settings.Prompts.Count) return;

        var p = _settings.Prompts[idx];
        _settings.Prompts.RemoveAt(idx);
        _settings.Prompts.Insert(newIdx, p);

        _suppressEvents = true;
        dgvActive.Rows.Clear();
        foreach (var prompt in _settings.Prompts)
            AddGridRow(prompt);
        _suppressEvents = false;

        dgvActive.ClearSelection();
        dgvActive.Rows[newIdx].Selected = true;
    }

    // ── Grid Events ───────────────────────────────────────────────────────────
    private void DgvActive_SelectionChanged(object? sender, EventArgs e)
    {
        if (_suppressEvents) return;

        bool has = dgvActive.SelectedRows.Count > 0;
        btnRemovePrompt.Enabled = has;

        if (has)
        {
            int idx = dgvActive.SelectedRows[0].Index;
            btnMoveUp.Enabled   = idx > 0;
            btnMoveDown.Enabled = idx < dgvActive.Rows.Count - 1;
        }
        else
        {
            btnMoveUp.Enabled = btnMoveDown.Enabled = false;
        }
    }

    private void DgvActive_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (_suppressEvents) return;
        if (e.RowIndex < 0 || e.RowIndex >= _settings.Prompts.Count) return;

        var prompt  = _settings.Prompts[e.RowIndex];
        var colName = dgvActive.Columns[e.ColumnIndex].Name;

        if (colName == "colType")
        {
            var raw = dgvActive.Rows[e.RowIndex].Cells["colType"].Value?.ToString();
            prompt.PromptType = LabelToType(raw);
        }
        else if (colName == "colDisplayText")
        {
            prompt.DisplayText = dgvActive.Rows[e.RowIndex].Cells["colDisplayText"].Value?.ToString() ?? "";
        }
    }

    // ── Action Buttons ────────────────────────────────────────────────────────
    private void UpdateActionButtons()
    {
        bool hasPrompts = _settings.Prompts.Count > 0;
        btnPreview.Enabled = hasPrompts;
        btnApply.Enabled   = hasPrompts && !string.IsNullOrEmpty(_settings.ConnectionString);
    }

    private void PreviewSql()
    {
        SaveSettings();
        var sql = _sqlGenerator.GeneratePreview(_settings.Prompts);
        new SqlPreviewForm(sql).ShowDialog(this);
    }

    private async Task ApplyToDatabase()
    {
        if (string.IsNullOrEmpty(_settings.ConnectionString))
        {
            MessageBox.Show(
                "Please set up the database connection first via File → Connection Settings.",
                "No Connection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (MessageBox.Show(
            "This will execute ALTER PROCEDURE on [dbo].[spGetNextVerifyPrompt].\n\nContinue?",
            "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        SaveSettings();
        btnApply.Enabled = false;
        SetStatus("Applying to database…");

        try
        {
            var sql = _sqlGenerator.GenerateForExecution(_settings.Prompts);
            await _dbService.ExecuteAsync(_settings.ConnectionString, sql);
            SetStatus("Stored procedure updated successfully.");
            MessageBox.Show("Stored procedure updated successfully!", "Done",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            SetStatus($"Error: {ex.Message}");
            MessageBox.Show($"Failed to apply changes:\n\n{ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnApply.Enabled = true;
        }
    }

    private void ShowConnectionSettings()
    {
        var form = new ConnectionSettingsForm(_settings.ConnectionString);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _settings.ConnectionString = form.ConnectionString;
            SaveSettings();
            UpdateActionButtons();
            SetStatus("Connection settings saved.");
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void SetStatus(string msg) => lblStatus.Text = msg;

    private static string DefaultDisplayText(string name) => name switch
    {
        "PO"           => "Enter PO #",
        "Route"        => "Enter Route #",
        "TruckCompany" => "Select Truck Company",
        _              => $"Select {name}"
    };

    private static string TypeLabel(int type) => type switch
    {
        1 => "1 – Alpha  (free-text entry)",
        2 => "2 – Numeric  (number entry)",
        _ => "3 – List  (select from table)"
    };

    private static int LabelToType(string? s) =>
        s?.StartsWith("1") == true ? 1 : s?.StartsWith("2") == true ? 2 : 3;
}
