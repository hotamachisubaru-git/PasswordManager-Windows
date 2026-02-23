using System.Text;
using System.Text.Json;
using PasswordManagerApp.Models;

namespace PasswordManagerApp.Services;

public enum VaultLoadStatus
{
    Success,
    FileMissing,
    InvalidPassword,
    Corrupted,
    IoError
}

public sealed record VaultLoadResult(VaultLoadStatus Status, VaultData? VaultData, string? ErrorMessage = null)
{
    public static VaultLoadResult SuccessResult(VaultData data) => new(VaultLoadStatus.Success, data);
}

public sealed class VaultFileService
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public VaultFileService(string? defaultVaultPath = null)
    {
        DefaultVaultPath = defaultVaultPath ?? ResolveDefaultVaultPath();
    }

    public string DefaultVaultPath { get; }

    public bool VaultExists(string? path = null)
    {
        return File.Exists(path ?? DefaultVaultPath);
    }

    public VaultLoadResult LoadVault(string masterPassword, string? path = null)
    {
        var vaultPath = path ?? DefaultVaultPath;

        if (!File.Exists(vaultPath))
        {
            return new VaultLoadResult(VaultLoadStatus.FileMissing, null);
        }

        try
        {
            var json = File.ReadAllText(vaultPath, Encoding.UTF8);
            var envelope = JsonSerializer.Deserialize<VaultEnvelope>(json, _jsonOptions);
            if (envelope is null)
            {
                return new VaultLoadResult(VaultLoadStatus.Corrupted, null, "Vault data is empty.");
            }

            if (!CryptoService.TryDecryptVault(envelope, masterPassword, out var data) || data is null)
            {
                return new VaultLoadResult(VaultLoadStatus.InvalidPassword, null);
            }

            NormalizeVault(data);
            return VaultLoadResult.SuccessResult(data);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new VaultLoadResult(VaultLoadStatus.IoError, null, ex.Message);
        }
        catch (IOException ex)
        {
            return new VaultLoadResult(VaultLoadStatus.IoError, null, ex.Message);
        }
        catch (JsonException ex)
        {
            return new VaultLoadResult(VaultLoadStatus.Corrupted, null, ex.Message);
        }
    }

    public void SaveVault(VaultData vaultData, string masterPassword, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(vaultData);
        ArgumentException.ThrowIfNullOrWhiteSpace(masterPassword);

        var vaultPath = path ?? DefaultVaultPath;
        var folder = Path.GetDirectoryName(vaultPath);
        if (string.IsNullOrWhiteSpace(folder))
        {
            throw new InvalidOperationException("Invalid vault path.");
        }

        Directory.CreateDirectory(folder);

        var envelope = CryptoService.EncryptVault(vaultData, masterPassword);
        var json = JsonSerializer.Serialize(envelope, _jsonOptions);
        var tempPath = $"{vaultPath}.tmp";

        File.WriteAllText(tempPath, json, new UTF8Encoding(false));
        if (File.Exists(vaultPath))
        {
            File.Replace(tempPath, vaultPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(tempPath, vaultPath);
        }
    }

    private static string ResolveDefaultVaultPath()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(root, "PasswordManagerApp");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "vault.pmv1");
    }

    private static void NormalizeVault(VaultData data)
    {
        data.Entries ??= new List<PasswordEntry>();

        var now = DateTimeOffset.UtcNow;
        var unique = new HashSet<Guid>();

        foreach (var entry in data.Entries)
        {
            if (entry.Id == Guid.Empty || !unique.Add(entry.Id))
            {
                entry.Id = Guid.NewGuid();
                unique.Add(entry.Id);
            }

            if (entry.CreatedAtUtc == default)
            {
                entry.CreatedAtUtc = now;
            }

            if (entry.UpdatedAtUtc == default)
            {
                entry.UpdatedAtUtc = entry.CreatedAtUtc;
            }

            entry.Title ??= string.Empty;
            entry.Url ??= string.Empty;
            entry.Username ??= string.Empty;
            entry.Password ??= string.Empty;
            entry.Notes ??= string.Empty;
        }
    }
}
