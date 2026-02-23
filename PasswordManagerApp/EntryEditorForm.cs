using PasswordManagerApp.Models;
using PasswordManagerApp.Services;

namespace PasswordManagerApp;

public sealed class EntryEditorForm : Form
{
    private readonly bool _isEditMode;
    private readonly TextBox _titleTextBox = new() { Width = 430 };
    private readonly TextBox _urlTextBox = new() { Width = 430 };
    private readonly TextBox _usernameTextBox = new() { Width = 430 };
    private readonly TextBox _passwordTextBox = new() { Width = 320, UseSystemPasswordChar = true };
    private readonly TextBox _notesTextBox = new() { Width = 430, Height = 120, Multiline = true, ScrollBars = ScrollBars.Vertical };

    public EntryEditorForm(PasswordEntry? sourceEntry = null)
    {
        _isEditMode = sourceEntry is not null;
        EditedEntry = sourceEntry?.Clone() ?? new PasswordEntry();

        Text = _isEditMode ? "エントリ編集" : "エントリ追加";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Width = 610;
        Height = 460;

        InitializeLayout();
        BindExistingValues();
    }

    public PasswordEntry EditedEntry { get; }

    private void InitializeLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            Padding = new Padding(16)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        layout.Controls.Add(new Label { Text = "タイトル", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 0);
        layout.Controls.Add(_titleTextBox, 1, 0);

        layout.Controls.Add(new Label { Text = "URL", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 1);
        layout.Controls.Add(_urlTextBox, 1, 1);

        layout.Controls.Add(new Label { Text = "ユーザー名", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 2);
        layout.Controls.Add(_usernameTextBox, 1, 2);

        layout.Controls.Add(new Label { Text = "パスワード", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 3);

        var passwordPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            WrapContents = false
        };
        var showCheckBox = new CheckBox { Text = "表示", AutoSize = true, Padding = new Padding(0, 4, 0, 0) };
        showCheckBox.CheckedChanged += (_, _) => _passwordTextBox.UseSystemPasswordChar = !showCheckBox.Checked;

        var generateButton = new Button { Text = "生成", Width = 80 };
        generateButton.Click += (_, _) => _passwordTextBox.Text = PasswordGenerator.Generate();

        passwordPanel.Controls.Add(_passwordTextBox);
        passwordPanel.Controls.Add(showCheckBox);
        passwordPanel.Controls.Add(generateButton);

        layout.Controls.Add(passwordPanel, 1, 3);

        layout.Controls.Add(new Label { Text = "メモ", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 4);
        layout.Controls.Add(_notesTextBox, 1, 4);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true
        };
        var cancelButton = new Button { Text = "キャンセル", Width = 110, DialogResult = DialogResult.Cancel };
        var okButton = new Button { Text = "保存", Width = 110 };
        okButton.Click += (_, _) => Submit();

        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(okButton);

        layout.Controls.Add(buttons, 0, 6);
        layout.SetColumnSpan(buttons, 2);

        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    private void BindExistingValues()
    {
        _titleTextBox.Text = EditedEntry.Title;
        _urlTextBox.Text = EditedEntry.Url;
        _usernameTextBox.Text = EditedEntry.Username;
        _passwordTextBox.Text = EditedEntry.Password;
        _notesTextBox.Text = EditedEntry.Notes;
    }

    private void Submit()
    {
        if (string.IsNullOrWhiteSpace(_titleTextBox.Text) && string.IsNullOrWhiteSpace(_urlTextBox.Text))
        {
            MessageBox.Show(this, "タイトルまたはURLを入力してください。", "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(_passwordTextBox.Text))
        {
            MessageBox.Show(this, "パスワードを入力してください。", "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var now = DateTimeOffset.UtcNow;

        if (!_isEditMode)
        {
            EditedEntry.Id = Guid.NewGuid();
            EditedEntry.CreatedAtUtc = now;
        }
        else if (EditedEntry.CreatedAtUtc == default)
        {
            EditedEntry.CreatedAtUtc = now;
        }

        EditedEntry.Title = _titleTextBox.Text.Trim();
        EditedEntry.Url = _urlTextBox.Text.Trim();
        EditedEntry.Username = _usernameTextBox.Text.Trim();
        EditedEntry.Password = _passwordTextBox.Text;
        EditedEntry.Notes = _notesTextBox.Text.Trim();
        EditedEntry.UpdatedAtUtc = now;

        DialogResult = DialogResult.OK;
        Close();
    }
}
