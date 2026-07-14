using AccountManager.Models;
using AccountManager.Services;

namespace AccountManager.Tests;

public sealed class CredentialRepositoryTests
{
    [Fact]
    public void CrudAndSearchAllowDuplicateDomains()
    {
        var repository = new CredentialRepository();
        var first = Entry("Work", "me@work.test");
        var second = Entry("Personal", "me@home.test");
        repository.Add(first);
        repository.Add(second);

        Assert.Equal(2, repository.All.Count);
        Assert.Single(repository.Search("WORK"));
        Assert.Equal(2, repository.Search("example.com").Count);

        first.Name = "Updated";
        repository.Update(first);
        Assert.Single(repository.Search("updated"));
        Assert.True(repository.Delete(second.Id));
        Assert.Single(repository.All);
    }

    [Theory]
    [InlineData("example.com", "https://example.com/")]
    [InlineData("http://example.com/login", "http://example.com/login")]
    public void ValidatorNormalizesHttpUrls(string input, string expected)
    {
        var entry = Entry("Example", "me@example.com");
        entry.WebsiteUrl = input;
        Assert.True(CredentialValidator.TryValidateAndNormalize(entry, out _));
        Assert.Equal(expected, entry.WebsiteUrl);
    }

    [Theory]
    [InlineData("file:///c:/secret")]
    [InlineData("javascript:alert(1)")]
    [InlineData("not a valid host")]
    public void ValidatorRejectsUnsafeOrInvalidUrls(string url)
    {
        var entry = Entry("Example", "me@example.com");
        entry.WebsiteUrl = url;
        Assert.False(CredentialValidator.TryValidateAndNormalize(entry, out _));
    }

    private static CredentialEntry Entry(string name, string username) => new()
    {
        Name = name,
        Username = username,
        WebsiteUrl = "https://example.com/",
        Password = "password"
    };
}
