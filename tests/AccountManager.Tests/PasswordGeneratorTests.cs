using AccountManager.Services;

namespace AccountManager.Tests;

public sealed class PasswordGeneratorTests
{
    [Fact]
    public void GeneratedPasswordHasRequestedLengthAndEverySelectedCategory()
    {
        var generator = new PasswordGenerator();
        var password = generator.Generate(new PasswordGenerationOptions(32));

        Assert.Equal(32, password.Length);
        Assert.Contains(password, char.IsUpper);
        Assert.Contains(password, char.IsLower);
        Assert.Contains(password, char.IsDigit);
        Assert.Contains(password, c => !char.IsLetterOrDigit(c));
        Assert.Equal("Very strong", generator.DescribeStrength(password));
    }

    [Fact]
    public void GeneratorValidatesLengthAndCategorySelection()
    {
        var generator = new PasswordGenerator();
        Assert.Throws<ArgumentOutOfRangeException>(() => generator.Generate(new PasswordGenerationOptions(11)));
        Assert.Throws<ArgumentException>(() => generator.Generate(new PasswordGenerationOptions(20, false, false, false, false)));
    }
}
