using System.Security.Cryptography;

namespace PasswordManagerApp.Services;

public static class PasswordGenerator
{
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%^&*()-_=+[]{};:,.?";
    private static readonly string Pool = $"{Upper}{Lower}{Digits}{Symbols}";

    public static string Generate(int length = 20)
    {
        if (length < 8)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Length must be at least 8.");
        }

        var chars = new List<char>
        {
            Upper[RandomNumberGenerator.GetInt32(Upper.Length)],
            Lower[RandomNumberGenerator.GetInt32(Lower.Length)],
            Digits[RandomNumberGenerator.GetInt32(Digits.Length)],
            Symbols[RandomNumberGenerator.GetInt32(Symbols.Length)]
        };

        while (chars.Count < length)
        {
            chars.Add(Pool[RandomNumberGenerator.GetInt32(Pool.Length)]);
        }

        for (var i = chars.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars.ToArray());
    }
}
