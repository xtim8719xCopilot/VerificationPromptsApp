namespace VerificationPromptsApp.Forms;

public class SqlPreviewForm : Form
{
    public SqlPreviewForm(string sql)
    {
        Text          = "Preview Generated SQL";
        Size          = new Size(820, 620);
        MinimumSize   = new Size(600, 400);
        StartPosition = FormStartPosition.CenterParent;
        Font          = new Font("Segoe UI", 9.5f);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var txtSql = new RichTextBox
        {
            Dock      = DockStyle.Fill,
            Text      = sql,
            Font      = new Font("Consolas", 10),
            ReadOnly  = true,
            BackColor = Color.FromArgb(28, 28, 28),
            ForeColor = Color.FromArgb(212, 212, 212),
            ScrollBars = RichTextBoxScrollBars.Both,
            WordWrap  = false
        };
        layout.Controls.Add(txtSql, 0, 0);

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 4, 0, 0)
        };

        var btnClose = new Button { Text = "Close", Width = 80, Height = 32 };
        btnClose.Click += (_, _) => Close();

        var btnCopy = new Button { Text = "Copy to Clipboard", Width = 145, Height = 32 };
        btnCopy.Click += (_, _) =>
        {
            Clipboard.SetText(sql);
            btnCopy.Text = "Copied ✓";
            Task.Delay(1500).ContinueWith(_ => btnCopy.Invoke(() => btnCopy.Text = "Copy to Clipboard"));
        };

        btnBar.Controls.AddRange(new Control[] { btnClose, btnCopy });
        layout.Controls.Add(btnBar, 0, 1);

        Controls.Add(layout);
        AcceptButton = btnClose;
    }
}
