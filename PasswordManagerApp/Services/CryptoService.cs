using System.Security.Cryptography;
using System.Text.Json;
using PasswordManagerApp.Models;

namespace PasswordManagerApp.Services;

public static class CryptoService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public const int DefaultKdfIterations = 210_000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static VaultEnvelope EncryptVault(VaultData vault, string masterPassword, int? kdfIterations = null)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentException.ThrowIfNullOrWhiteSpace(masterPassword);

        var iterations = kdfIterations.GetValueOrDefault(DefaultKdfIterations);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = DeriveKey(masterPassword, salt, iterations);
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(vault, JsonOptions);
        var cipherText = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plaintext, cipherText, tag);

            return new VaultEnvelope
            {
                FormatVersion = 1,
                KdfIterations = iterations,
                SaltBase64 = Convert.ToBase64String(salt),
                NonceBase64 = Convert.ToBase64String(nonce),
                CipherTextBase64 = Convert.ToBase64String(cipherText),
                TagBase64 = Convert.ToBase64String(tag)
            };
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public static bool TryDecryptVault(VaultEnvelope envelope, string masterPassword, out VaultData? vaultData)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentException.ThrowIfNullOrWhiteSpace(masterPassword);

        vaultData = null;

        try
        {
            var salt = Convert.FromBase64String(envelope.SaltBase64);
            var nonce = Convert.FromBase64String(envelope.NonceBase64);
            var cipherText = Convert.FromBase64String(envelope.CipherTextBase64);
            var tag = Convert.FromBase64String(envelope.TagBase64);
            var key = DeriveKey(masterPassword, salt, envelope.KdfIterations);
            var plaintext = new byte[cipherText.Length];

            try
            {
                using var aes = new AesGcm(key, tag.Length);
                aes.Decrypt(nonce, cipherText, tag, plaintext);
                vaultData = JsonSerializer.Deserialize<VaultData>(plaintext, JsonOptions);
                return vaultData is not null;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
        catch (Exception ex) when (ex is FormatException or JsonException or CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    private static byte[] DeriveKey(string masterPassword, byte[] salt, int iterations)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password: masterPassword,
            salt: salt,
            iterations: iterations,
            hashAlgorithm: HashAlgorithmName.SHA256,
            outputLength: KeySize);
    }
}
