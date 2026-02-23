namespace PasswordManagerApp;

public enum MasterPasswordMode
{
    CreateVault,
    UnlockVault
}

public sealed class MasterPasswordForm : Form
{
    private readonly MasterPasswordMode _mode;
    private readonly TextBox _passwordTextBox = new() { UseSystemPasswordChar = true, Width = 320 };
    private readonly TextBox _confirmTextBox = new() { UseSystemPasswordChar = true, Width = 320 };

    public MasterPasswordForm(MasterPasswordMode mode)
    {
        _mode = mode;
        Text = mode == MasterPasswordMode.CreateVault ? "保管庫の作成" : "保管庫を開く";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        Width = 430;
        Height = mode == MasterPasswordMode.CreateVault ? 280 : 220;

        InitializeLayout();
    }

    public string MasterPassword => _passwordTextBox.Text;

    private void InitializeLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var instruction = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(360, 0),
            Text = _mode == MasterPasswordMode.CreateVault
                ? "保管庫を暗号化するマスターパスワードを設定してください。8文字以上を推奨します。"
                : "マスターパスワードを入力して保管庫を開いてください。"
        };
        layout.Controls.Add(instruction, 0, 0);
        layout.SetColumnSpan(instruction, 2);

        layout.Controls.Add(new Label { Text = "パスワード", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 1);
        layout.Controls.Add(_passwordTextBox, 1, 1);

        if (_mode == MasterPasswordMode.CreateVault)
        {
            layout.Controls.Add(new Label { Text = "確認入力", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 2);
            layout.Controls.Add(_confirmTextBox, 1, 2);
        }

        var showCheckBox = new CheckBox { Text = "パスワードを表示する", AutoSize = true };
        showCheckBox.CheckedChanged += (_, _) =>
        {
            _passwordTextBox.UseSystemPasswordChar = !showCheckBox.Checked;
            _confirmTextBox.UseSystemPasswordChar = !showCheckBox.Checked;
        };
        layout.Controls.Add(showCheckBox, 1, _mode == MasterPasswordMode.CreateVault ? 3 : 2);

        var buttonPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true
        };

        var cancelButton = new Button { Text = "キャンセル", DialogResult = DialogResult.Cancel, Width = 110 };
        var okButton = new Button { Text = _mode == MasterPasswordMode.CreateVault ? "作成" : "開く", Width = 110 };
        okButton.Click += (_, _) => Submit();

        buttonPanel.Controls.Add(cancelButton);
        buttonPanel.Controls.Add(okButton);

        layout.Controls.Add(buttonPanel, 0, _mode == MasterPasswordMode.CreateVault ? 4 : 3);
        layout.SetColumnSpan(buttonPanel, 2);

        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    private void Submit()
    {
        var password = _passwordTextBox.Text;
        if (string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show(this, "パスワードを入力してください。", "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_mode == MasterPasswordMode.CreateVault)
        {
            if (password.Length < 8)
            {
                MessageBox.Show(this, "8文字以上のパスワードを設定してください。", "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.Equals(password, _confirmTextBox.Text, StringComparison.Ordinal))
            {
                MessageBox.Show(this, "確認入力が一致しません。", "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
