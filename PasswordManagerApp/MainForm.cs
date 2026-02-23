using PasswordManagerApp.Models;
using PasswordManagerApp.Services;

namespace PasswordManagerApp;

public sealed class MainForm : Form
{
    private readonly VaultFileService _vaultFileService = new();
    private readonly CsvVaultService _csvVaultService = new();

    private readonly TextBox _searchTextBox = new() { Width = 250 };
    private readonly DataGridView _entriesGrid = new();
    private readonly Label _statusLabel = new()
    {
        AutoSize = true,
        Padding = new Padding(10, 8, 10, 10),
        Text = "起動中..."
    };
    private readonly System.Windows.Forms.Timer _clipboardClearTimer = new() { Interval = 30_000 };

    private VaultData _vaultData = new();
    private string _masterPassword = string.Empty;
    private string? _ownedClipboardValue;

    public MainForm()
    {
        Text = "Password Manager";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 1180;
        Height = 740;
        MinimumSize = new Size(960, 620);
        KeyPreview = true;

        InitializeLayout();
        InitializeGrid();
        WireEvents();
    }

    private void InitializeLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(10)
        };

        toolbar.Controls.Add(new Label
        {
            Text = "検索",
            AutoSize = true,
            Padding = new Padding(0, 8, 0, 0)
        });
        toolbar.Controls.Add(_searchTextBox);
        toolbar.Controls.Add(CreateActionButton("追加", (_, _) => AddEntry()));
        toolbar.Controls.Add(CreateActionButton("編集", (_, _) => EditSelectedEntry()));
        toolbar.Controls.Add(CreateActionButton("削除", (_, _) => DeleteSelectedEntry()));
        toolbar.Controls.Add(CreateActionButton("IDコピー", (_, _) => CopyUsername()));
        toolbar.Controls.Add(CreateActionButton("PWコピー", (_, _) => CopyPassword()));
        toolbar.Controls.Add(CreateActionButton("CSV取込", (_, _) => ImportFromCsv()));
        toolbar.Controls.Add(CreateActionButton("CSV書出", (_, _) => ExportToCsv()));
        toolbar.Controls.Add(CreateActionButton("保存", (_, _) => SaveVaultManually()));
        toolbar.Controls.Add(CreateActionButton("ロック", (_, _) => LockVault()));

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_entriesGrid, 0, 1);
        root.Controls.Add(_statusLabel, 0, 2);
    }

    private void InitializeGrid()
    {
        _entriesGrid.Dock = DockStyle.Fill;
        _entriesGrid.ReadOnly = true;
        _entriesGrid.AllowUserToAddRows = false;
        _entriesGrid.AllowUserToDeleteRows = false;
        _entriesGrid.AllowUserToResizeRows = false;
        _entriesGrid.MultiSelect = false;
        _entriesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _entriesGrid.RowHeadersVisible = false;
        _entriesGrid.AutoGenerateColumns = false;
        _entriesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "タイトル",
            DataPropertyName = nameof(EntryGridRow.Title),
            FillWeight = 24
        });
        _entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "URL",
            DataPropertyName = nameof(EntryGridRow.Url),
            FillWeight = 34
        });
        _entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "ユーザー名",
            DataPropertyName = nameof(EntryGridRow.Username),
            FillWeight = 20
        });
        _entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "更新日時",
            DataPropertyName = nameof(EntryGridRow.UpdatedAtLocal),
            FillWeight = 18
        });
    }

    private void WireEvents()
    {
        Shown += (_, _) => InitializeVaultWorkflow();
        FormClosing += (_, _) => ClearSensitiveState();
        _searchTextBox.TextChanged += (_, _) => RefreshGrid();
        _entriesGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditSelectedEntry();
            }
        };
        _clipboardClearTimer.Tick += (_, _) => ClearOwnedClipboard();
        KeyDown += MainForm_KeyDown;
    }

    private void MainForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.F)
        {
            _searchTextBox.Focus();
            _searchTextBox.SelectAll();
            e.Handled = true;
            return;
        }

        if (e.Control && e.KeyCode == Keys.N)
        {
            AddEntry();
            e.Handled = true;
            return;
        }

        if (e.Control && e.KeyCode == Keys.S)
        {
            SaveVaultManually();
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Delete && _entriesGrid.Focused)
        {
            DeleteSelectedEntry();
            e.Handled = true;
        }
    }

    private void InitializeVaultWorkflow()
    {
        if (!_vaultFileService.VaultExists())
        {
            using var createDialog = new MasterPasswordForm(MasterPasswordMode.CreateVault);
            if (createDialog.ShowDialog(this) != DialogResult.OK)
            {
                Close();
                return;
            }

            _masterPassword = createDialog.MasterPassword;
            _vaultData = new VaultData();
            if (!TrySaveVault(showSuccessStatus: false))
            {
                Close();
                return;
            }

            SetStatus("新しい保管庫を作成しました。");
        }
        else
        {
            if (!TryUnlockVault())
            {
                Close();
                return;
            }
        }

        RefreshGrid();
    }

    private bool TryUnlockVault()
    {
        while (true)
        {
            using var unlockDialog = new MasterPasswordForm(MasterPasswordMode.UnlockVault);
            if (unlockDialog.ShowDialog(this) != DialogResult.OK)
            {
                return false;
            }

            var result = _vaultFileService.LoadVault(unlockDialog.MasterPassword);
            switch (result.Status)
            {
                case VaultLoadStatus.Success:
                    _masterPassword = unlockDialog.MasterPassword;
                    _vaultData = result.VaultData ?? new VaultData();
                    SetStatus($"保管庫を開きました。{_vaultData.Entries.Count} 件を読み込みました。");
                    return true;
                case VaultLoadStatus.InvalidPassword:
                    MessageBox.Show(this, "パスワードが一致しません。", "認証エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    break;
                case VaultLoadStatus.Corrupted:
                    MessageBox.Show(this, "保管庫ファイルが壊れている可能性があります。", "読み込みエラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                case VaultLoadStatus.IoError:
                    MessageBox.Show(this, $"ファイルを読み込めませんでした: {result.ErrorMessage}", "I/O エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                case VaultLoadStatus.FileMissing:
                    MessageBox.Show(this, "保管庫ファイルが見つかりません。", "読み込みエラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                default:
                    return false;
            }
        }
    }

    private void RefreshGrid()
    {
        var keyword = _searchTextBox.Text.Trim();
        IEnumerable<PasswordEntry> query = _vaultData.Entries;

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(entry =>
                ContainsIgnoreCase(entry.Title, keyword) ||
                ContainsIgnoreCase(entry.Url, keyword) ||
                ContainsIgnoreCase(entry.Username, keyword) ||
                ContainsIgnoreCase(entry.Notes, keyword));
        }

        var rows = query
            .OrderBy(entry => entry.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(entry => entry.Username, StringComparer.CurrentCultureIgnoreCase)
            .Select(entry => new EntryGridRow
            {
                Id = entry.Id,
                Title = string.IsNullOrWhiteSpace(entry.Title) ? "(無題)" : entry.Title,
                Url = entry.Url,
                Username = entry.Username,
                UpdatedAtLocal = entry.UpdatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
            })
            .ToList();

        _entriesGrid.DataSource = rows;
    }

    private void AddEntry()
    {
        using var editor = new EntryEditorForm();
        if (editor.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _vaultData.Entries.Add(editor.EditedEntry);
        if (!TrySaveVault(showSuccessStatus: false))
        {
            return;
        }

        RefreshGrid();
        SetStatus("エントリを追加しました。");
    }

    private void EditSelectedEntry()
    {
        var selected = GetSelectedEntry();
        if (selected is null)
        {
            MessageBox.Show(this, "編集するエントリを選択してください。", "未選択", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var editor = new EntryEditorForm(selected);
        if (editor.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var edited = editor.EditedEntry;
        selected.Title = edited.Title;
        selected.Url = edited.Url;
        selected.Username = edited.Username;
        selected.Password = edited.Password;
        selected.Notes = edited.Notes;
        selected.UpdatedAtUtc = edited.UpdatedAtUtc;

        if (!TrySaveVault(showSuccessStatus: false))
        {
            return;
        }

        RefreshGrid();
        SetStatus("エントリを更新しました。");
    }

    private void DeleteSelectedEntry()
    {
        var selected = GetSelectedEntry();
        if (selected is null)
        {
            MessageBox.Show(this, "削除するエントリを選択してください。", "未選択", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"「{selected.Title}」を削除しますか？",
            "削除確認",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _vaultData.Entries.Remove(selected);
        if (!TrySaveVault(showSuccessStatus: false))
        {
            return;
        }

        RefreshGrid();
        SetStatus("エントリを削除しました。");
    }

    private void CopyUsername()
    {
        CopySelectedField(entry => entry.Username, "ユーザー名");
    }

    private void CopyPassword()
    {
        CopySelectedField(entry => entry.Password, "パスワード");
    }

    private void CopySelectedField(Func<PasswordEntry, string> selector, string label)
    {
        var selected = GetSelectedEntry();
        if (selected is null)
        {
            MessageBox.Show(this, "エントリを選択してください。", "未選択", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var value = selector(selected);
        if (string.IsNullOrWhiteSpace(value))
        {
            MessageBox.Show(this, $"{label} が空です。", "コピー不可", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Clipboard.SetText(value);
            _ownedClipboardValue = value;
            _clipboardClearTimer.Stop();
            _clipboardClearTimer.Start();
            SetStatus($"{label}をコピーしました。30秒後に自動でクリップボードを消去します。");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"クリップボードへのコピーに失敗しました: {ex.Message}", "コピーエラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ImportFromCsv()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "CSVファイル (*.csv)|*.csv|すべてのファイル (*.*)|*.*",
            Title = "ブラウザから出力した CSV を選択"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        CsvImportResult result;
        try
        {
            result = _csvVaultService.ImportFromCsv(dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"CSVの読み込みに失敗しました: {ex.Message}", "取込エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (result.Entries.Count == 0)
        {
            MessageBox.Show(this, "取り込める行が見つかりませんでした。", "取込結果", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var existing = new HashSet<string>(
            _vaultData.Entries.Select(BuildDeduplicationKey),
            StringComparer.OrdinalIgnoreCase);

        var addedCount = 0;
        var duplicateCount = 0;

        foreach (var entry in result.Entries)
        {
            if (existing.Add(BuildDeduplicationKey(entry)))
            {
                _vaultData.Entries.Add(entry);
                addedCount++;
            }
            else
            {
                duplicateCount++;
            }
        }

        if (addedCount > 0 && !TrySaveVault(showSuccessStatus: false))
        {
            return;
        }

        RefreshGrid();
        MessageBox.Show(
            this,
            $"CSV取込が完了しました。\n追加: {addedCount}\n重複スキップ: {duplicateCount}\n無効行: {result.SkippedRows}",
            "取込結果",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        SetStatus($"{addedCount} 件を取り込みました。");
    }

    private void ExportToCsv()
    {
        if (_vaultData.Entries.Count == 0)
        {
            MessageBox.Show(this, "書き出すデータがありません。", "CSV書出", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSVファイル (*.csv)|*.csv",
            FileName = $"passwords-{DateTime.Now:yyyyMMdd}.csv",
            Title = "CSV書き出し先を選択"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _csvVaultService.ExportToCsv(dialog.FileName, _vaultData.Entries);
            SetStatus($"CSVを書き出しました: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"CSV書き出しに失敗しました: {ex.Message}", "書出エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveVaultManually()
    {
        TrySaveVault(showSuccessStatus: true);
    }

    private bool TrySaveVault(bool showSuccessStatus)
    {
        if (string.IsNullOrWhiteSpace(_masterPassword))
        {
            return false;
        }

        try
        {
            _vaultFileService.SaveVault(_vaultData, _masterPassword);
            if (showSuccessStatus)
            {
                SetStatus("保管庫を保存しました。");
            }

            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"保存に失敗しました: {ex.Message}", "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void LockVault()
    {
        ClearSensitiveState();
        _searchTextBox.Text = string.Empty;
        _entriesGrid.DataSource = new List<EntryGridRow>();
        SetStatus("保管庫をロックしました。");

        if (!TryUnlockVault())
        {
            Close();
            return;
        }

        RefreshGrid();
    }

    private PasswordEntry? GetSelectedEntry()
    {
        if (_entriesGrid.CurrentRow?.DataBoundItem is not EntryGridRow selectedRow)
        {
            return null;
        }

        return _vaultData.Entries.FirstOrDefault(entry => entry.Id == selectedRow.Id);
    }

    private void ClearOwnedClipboard()
    {
        _clipboardClearTimer.Stop();
        if (string.IsNullOrWhiteSpace(_ownedClipboardValue))
        {
            return;
        }

        try
        {
            if (Clipboard.ContainsText() && string.Equals(Clipboard.GetText(), _ownedClipboardValue, StringComparison.Ordinal))
            {
                Clipboard.Clear();
            }
        }
        catch
        {
            // Ignore clipboard access collisions with other applications.
        }
        finally
        {
            _ownedClipboardValue = null;
        }
    }

    private void ClearSensitiveState()
    {
        _masterPassword = string.Empty;
        _vaultData = new VaultData();
        ClearOwnedClipboard();
    }

    private void SetStatus(string message)
    {
        _statusLabel.Text = $"{DateTime.Now:HH:mm:ss}  {message}";
    }

    private static bool ContainsIgnoreCase(string source, string keyword)
    {
        return source.Contains(keyword, StringComparison.CurrentCultureIgnoreCase);
    }

    private static string BuildDeduplicationKey(PasswordEntry entry)
    {
        return $"{entry.Title.Trim().ToLowerInvariant()}|{entry.Url.Trim().ToLowerInvariant()}|{entry.Username.Trim().ToLowerInvariant()}";
    }

    private static Button CreateActionButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            Width = 95,
            Height = 32,
            Margin = new Padding(4)
        };
        button.Click += onClick;
        return button;
    }

    private sealed class EntryGridRow
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Url { get; init; } = string.Empty;
        public string Username { get; init; } = string.Empty;
        public string UpdatedAtLocal { get; init; } = string.Empty;
    }
}
