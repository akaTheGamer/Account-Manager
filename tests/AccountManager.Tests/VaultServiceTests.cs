using System.Text.Json;
using AccountManager.Models;
using AccountManager.Services;

namespace AccountManager.Tests;

public sealed class VaultServiceTests : IDisposable
{
    private const string Password = "correct horse battery staple";
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AccountManagerTests", Guid.NewGuid().ToString("N"));
    private string VaultPath => Path.Combine(_directory, "vault.json");

    [Fact]
    public async Task CreateAndUnlockRoundTripsEntries()
    {
        var service = new VaultService(VaultPath);
        var entry = NewEntry();
        await service.CreateAsync(Password, new[] { entry });
        service.Lock();

        var result = await service.UnlockAsync(Password);

        Assert.True(result.Success);
        Assert.False(result.RecoveredFromBackup);
        Assert.Single(result.Entries);
        Assert.Equal(entry.Password, result.Entries[0].Password);
    }

    [Fact]
    public async Task WrongPasswordIsRejected()
    {
        var service = new VaultService(VaultPath);
        await service.CreateAsync(Password, Array.Empty<CredentialEntry>());
        service.Lock();

        var result = await service.UnlockAsync("this password is incorrect");

        Assert.False(result.Success);
        Assert.False(service.IsUnlocked);
    }

    [Fact]
    public async Task TamperedCiphertextIsRejected()
    {
        var service = new VaultService(VaultPath);
        await service.CreateAsync(Password, new[] { NewEntry() });
        service.Lock();
        var envelope = JsonSerializer.Deserialize<VaultEnvelope>(await File.ReadAllBytesAsync(VaultPath))!;
        var bytes = Convert.FromBase64String(envelope.Ciphertext);
        bytes[0] ^= 0x40;
        envelope.Ciphertext = Convert.ToBase64String(bytes);
        await File.WriteAllBytesAsync(VaultPath, JsonSerializer.SerializeToUtf8Bytes(envelope));

        var result = await service.UnlockAsync(Password);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task EverySaveUsesANewNonceAndKeepsEncryptedBackup()
    {
        var service = new VaultService(VaultPath);
        var entries = new[] { NewEntry() };
        await service.CreateAsync(Password, entries);
        var first = JsonSerializer.Deserialize<VaultEnvelope>(await File.ReadAllBytesAsync(VaultPath))!;

        entries[0].Notes = "changed";
        await service.SaveAsync(entries);
        var second = JsonSerializer.Deserialize<VaultEnvelope>(await File.ReadAllBytesAsync(VaultPath))!;

        Assert.NotEqual(first.Nonce, second.Nonce);
        Assert.True(File.Exists(Path.ChangeExtension(VaultPath, ".bak")));
        Assert.DoesNotContain("changed", await File.ReadAllTextAsync(VaultPath));
    }

    [Fact]
    public async Task ValidBackupCanRecoverDamagedPrimary()
    {
        var service = new VaultService(VaultPath);
        await service.CreateAsync(Password, new[] { NewEntry() });
        await service.SaveAsync(new[] { NewEntry() });
        service.Lock();
        await File.WriteAllTextAsync(VaultPath, "damaged");

        var result = await service.UnlockAsync(Password);

        Assert.True(result.Success);
        Assert.True(result.RecoveredFromBackup);
    }

    [Fact]
    public async Task UnsupportedSchemaVersionIsRejected()
    {
        var service = new VaultService(VaultPath);
        await service.CreateAsync(Password, Array.Empty<CredentialEntry>());
        service.Lock();
        var envelope = JsonSerializer.Deserialize<VaultEnvelope>(await File.ReadAllBytesAsync(VaultPath))!;
        envelope.Version = 99;
        await File.WriteAllBytesAsync(VaultPath, JsonSerializer.SerializeToUtf8Bytes(envelope));

        Assert.False((await service.UnlockAsync(Password)).Success);
    }

    [Fact]
    public async Task MasterPasswordChangeInvalidatesOldPasswordIncludingBackup()
    {
        var service = new VaultService(VaultPath);
        var entries = new[] { NewEntry() };
        await service.CreateAsync(Password, entries);
        Assert.True(await service.ChangeMasterPasswordAsync(Password, "a completely new master password", entries));
        service.Lock();

        Assert.False((await service.UnlockAsync(Password)).Success);
        Assert.True((await service.UnlockAsync("a completely new master password")).Success);
    }

    private static CredentialEntry NewEntry() => new()
    {
        Name = "Example",
        WebsiteUrl = "https://example.com/",
        Username = "person@example.com",
        Password = "not stored in plaintext"
    };

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}
