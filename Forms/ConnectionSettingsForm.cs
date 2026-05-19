using Microsoft.Data.SqlClient;
using VerificationPromptsApp.Services;

namespace VerificationPromptsApp.Forms;

public class ConnectionSettingsForm : Form
{
    public string ConnectionString { get; private set; }

    private TextBox     txtServer   = null!;
    private TextBox     txtDatabase = null!;
    private RadioButton rdoWindows  = null!;
    private RadioButton rdoSqlAuth  = null!;
    private TextBox     txtUser     = null!;
    private TextBox     txtPassword = null!;
    private Label       lblResult   = null!;
    private Button      btnTest     = null!;

    public ConnectionSettingsForm(string currentConnectionString)
    {
        ConnectionString = currentConnectionString;
        Text             = "Database Connection Settings";
        Size             = new Size(430, 370);
        FormBorderStyle  = FormBorderStyle.FixedDialog;
        MaximizeBox      = false;
        MinimizeBox      = false;
        StartPosition    = FormStartPosition.CenterParent;
        Font             = new Font("Segoe UI", 9.5f);

        BuildUi();
        ParseExistingConnectionString(currentConnectionString);
    }

    private void BuildUi()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9,
            Padding = new Padding(14, 12, 14, 8)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 9; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        int r = 0;

        // Server
        layout.Controls.Add(RightLabel("Server:"), 0, r);
        txtServer = new TextBox { Dock = DockStyle.Fill };
        layout.Controls.Add(txtServer, 1, r++);

        // Database
        layout.Controls.Add(RightLabel("Database:"), 0, r);
        txtDatabase = new TextBox { Dock = DockStyle.Fill, Text = "Weighmaster" };
        layout.Controls.Add(txtDatabase, 1, r++);

        // Auth type
        layout.Controls.Add(RightLabel("Authentication:"), 0, r);
        var authFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        rdoWindows = new RadioButton { Text = "Windows Auth", Checked = true, AutoSize = true };
        rdoSqlAuth = new RadioButton { Text = "SQL Server Auth", AutoSize = true };
        rdoWindows.CheckedChanged += (_, _) => UpdateAuthFields();
        rdoSqlAuth.CheckedChanged += (_, _) => UpdateAuthFields();
        authFlow.Controls.AddRange(new Control[] { rdoWindows, rdoSqlAuth });
        layout.Controls.Add(authFlow, 1, r++);

        // Username
        layout.Controls.Add(RightLabel("Username:"), 0, r);
        txtUser = new TextBox { Dock = DockStyle.Fill };
        layout.Controls.Add(txtUser, 1, r++);

        // Password
        layout.Controls.Add(RightLabel("Password:"), 0, r);
        txtPassword = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
        layout.Controls.Add(txtPassword, 1, r++);

        // Spacer
        layout.RowStyles[r] = new RowStyle(SizeType.Absolute, 8);
        r++;

        // Test result label
        lblResult = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray, Text = ""
        };
        layout.Controls.Add(lblResult, 0, r);
        layout.SetColumnSpan(lblResult, 2);
        r++;

        // Test connection button
        btnTest = new Button { Text = "Test Connection", Dock = DockStyle.Fill };
        btnTest.Click += async (_, _) => await TestConnectionAsync();
        layout.Controls.Add(btnTest, 0, r);
        layout.SetColumnSpan(btnTest, 2);
        r++;

        // OK / Cancel
        var btnRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 4, 0, 0)
        };
        var btnCancel = new Button { Text = "Cancel", Width = 80, Height = 30, DialogResult = DialogResult.Cancel };
        var btnOk     = new Button { Text = "Save",   Width = 80, Height = 30 };
        btnOk.Click += (_, _) =>
        {
            ConnectionString = BuildConnectionString();
            DialogResult     = DialogResult.OK;
            Close();
        };
        btnRow.Controls.AddRange(new Control[] { btnCancel, btnOk });
        layout.Controls.Add(btnRow, 0, r);
        layout.SetColumnSpan(btnRow, 2);

        Controls.Add(layout);
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        UpdateAuthFields();
    }

    private void UpdateAuthFields()
    {
        bool sql = rdoSqlAuth.Checked;
        txtUser.Enabled     = sql;
        txtPassword.Enabled = sql;
    }

    private string BuildConnectionString()
    {
        var server = txtServer.Text.Trim();
        var db     = txtDatabase.Text.Trim();
        if (rdoWindows.Checked)
            return $"Server={server};Database={db};Integrated Security=true;TrustServerCertificate=true;";
        return $"Server={server};Database={db};User Id={txtUser.Text.Trim()};Password={txtPassword.Text};TrustServerCertificate=true;";
    }

    private void ParseExistingConnectionString(string cs)
    {
        if (string.IsNullOrWhiteSpace(cs)) return;
        try
        {
            var b = new SqlConnectionStringBuilder(cs);
            txtServer.Text   = b.DataSource;
            txtDatabase.Text = b.InitialCatalog;
            if (b.IntegratedSecurity)
            {
                rdoWindows.Checked = true;
            }
            else
            {
                rdoSqlAuth.Checked = true;
                txtUser.Text       = b.UserID;
                txtPassword.Text   = b.Password;
            }
        }
        catch { /* ignore malformed strings */ }
    }

    private async Task TestConnectionAsync()
    {
        var cs = BuildConnectionString();
        lblResult.Text      = "Testing…";
        lblResult.ForeColor = Color.Gray;
        btnTest.Enabled     = false;

        bool ok = await new DatabaseService().TestConnectionAsync(cs);

        lblResult.Text      = ok ? "✓  Connection successful!" : "✗  Connection failed — check server name and credentials.";
        lblResult.ForeColor = ok ? Color.Green : Color.Red;
        btnTest.Enabled     = true;
    }

    private static Label RightLabel(string text) =>
        new() { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
}
