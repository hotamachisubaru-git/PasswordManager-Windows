namespace PasswordManagerApp.Models;

public sealed class VaultEnvelope
{
    public int FormatVersion { get; set; } = 1;

    public int KdfIterations { get; set; }

    public string SaltBase64 { get; set; } = string.Empty;

    public string NonceBase64 { get; set; } = string.Empty;

    public string CipherTextBase64 { get; set; } = string.Empty;

    public string TagBase64 { get; set; } = string.Empty;
}
