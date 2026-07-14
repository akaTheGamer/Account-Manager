using System.Security.Cryptography;

namespace AccountManager.Services;

public sealed class PasswordGenerator : IPasswordGenerator
{
    private const string Uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lowercase = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%^&*()-_=+[]{};:,.?";

    public string Generate(PasswordGenerationOptions options)
    {
        if (options.Length is < 12 or > 64)
            throw new ArgumentOutOfRangeException(nameof(options), "Password length must be between 12 and 64.");

        var groups = new List<string>();
        if (options.Uppercase) groups.Add(Uppercase);
        if (options.Lowercase) groups.Add(Lowercase);
        if (options.Digits) groups.Add(Digits);
        if (options.Symbols) groups.Add(Symbols);
        if (groups.Count == 0)
            throw new ArgumentException("Select at least one character group.", nameof(options));

        var result = new List<char>(options.Length);
        result.AddRange(groups.Select(Pick));
        var all = string.Concat(groups);
        while (result.Count < options.Length)
            result.Add(Pick(all));

        for (var i = result.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }
        return new string(result.ToArray());
    }

    public int EvaluateStrength(string password)
    {
        if (string.IsNullOrEmpty(password)) return 0;
        var groups = 0;
        if (password.Any(char.IsUpper)) groups++;
        if (password.Any(char.IsLower)) groups++;
        if (password.Any(char.IsDigit)) groups++;
        if (password.Any(c => !char.IsLetterOrDigit(c))) groups++;
        var score = password.Length switch { >= 20 => 2, >= 14 => 1, _ => 0 } + groups;
        return score switch { <= 2 => 1, 3 => 2, 4 => 3, 5 => 4, _ => 5 };
    }

    public string DescribeStrength(string password) => EvaluateStrength(password) switch
    {
        0 => "No password",
        1 => "Very weak",
        2 => "Weak",
        3 => "Fair",
        4 => "Strong",
        _ => "Very strong"
    };

    private static char Pick(string source) => source[RandomNumberGenerator.GetInt32(source.Length)];
}
