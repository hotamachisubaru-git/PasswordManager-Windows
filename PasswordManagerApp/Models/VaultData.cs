namespace PasswordManagerApp.Models;

public sealed class VaultData
{
    public int SchemaVersion { get; set; } = 1;

    public List<PasswordEntry> Entries { get; set; } = new();
}
