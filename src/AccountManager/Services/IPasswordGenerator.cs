namespace AccountManager.Services;

public sealed record PasswordGenerationOptions(
    int Length = 20,
    bool Uppercase = true,
    bool Lowercase = true,
    bool Digits = true,
    bool Symbols = true);

public interface IPasswordGenerator
{
    string Generate(PasswordGenerationOptions options);
    int EvaluateStrength(string password);
    string DescribeStrength(string password);
}
