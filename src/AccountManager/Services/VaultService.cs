using System.Security.Cryptography;
using System.Text.Json;
using System.IO;
using AccountManager.Models;

namespace AccountManager.Services;

public sealed class VaultService : IVaultService
{
    public const int CurrentVersion = 1;
    public const int DefaultIterations = 600_000;
    private const string KdfName = "PBKDF2-HMAC-SHA256";
    private const int SaltSize = 32;
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _backupPath;
    private byte[]? _key;
    private byte[]? _salt;
    private int _iterations = DefaultIterations;

    public VaultService(string? vaultPath = null)
    {
        VaultPath = vaultPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AccountManager",
            "vault.json");
        _backupPath = Path.ChangeExtension(VaultPath, ".bak");
    }

    public bool Exists => File.Exists(VaultPath);
    public bool IsUnlocked => _key is not null;
    public string VaultPath { get; }

    public async Task CreateAsync(string masterPassword, IReadOnlyCollection<CredentialEntry> entries)
    {
        ValidateMasterPassword(masterPassword);
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (Exists)
                throw new InvalidOperationException("A vault already exists.");

            _salt = RandomNumberGenerator.GetBytes(SaltSize);
            _iterations = DefaultIterations;
            ReplaceKey(DeriveKey(masterPassword, _salt, _iterations));
            await SaveCoreAsync(entries).ConfigureAwait(false);
        }
        catch
        {
            Lock();
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<(bool Success, IReadOnlyList<CredentialEntry> Entries, bool RecoveredFromBackup)> UnlockAsync(string masterPassword)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            Lock();
            var primary = await TryDecryptFileAsync(VaultPath, masterPassword).ConfigureAwait(false);
            if (primary is not null)
            {
                SetUnlockedState(primary.Value.Key, primary.Value.Salt, primary.Value.Iterations);
                return (true, primary.Value.Data.Entries, false);
            }

            var backup = await TryDecryptFileAsync(_backupPath, masterPassword).ConfigureAwait(false);
            if (backup is not null)
            {
                SetUnlockedState(backup.Value.Key, backup.Value.Salt, backup.Value.Iterations);
                return (true, backup.Value.Data.Entries, true);
            }

            return (false, Array.Empty<CredentialEntry>(), false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(IReadOnlyCollection<CredentialEntry> entries)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            EnsureUnlocked();
            await SaveCoreAsync(entries).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> ChangeMasterPasswordAsync(
        string currentPassword,
        string newPassword,
        IReadOnlyCollection<CredentialEntry> entries)
    {
        ValidateMasterPassword(newPassword);
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            EnsureUnlocked();
            var verified = await TryDecryptFileAsync(VaultPath, currentPassword).ConfigureAwait(false)
                ?? await TryDecryptFileAsync(_backupPath, currentPassword).ConfigureAwait(false);
            if (verified is null)
                return false;

            CryptographicOperations.ZeroMemory(verified.Value.Key);
            var newSalt = RandomNumberGenerator.GetBytes(SaltSize);
            var newKey = DeriveKey(newPassword, newSalt, DefaultIterations);
            _salt = newSalt;
            _iterations = DefaultIterations;
            ReplaceKey(newKey);
            await SaveCoreAsync(entries).ConfigureAwait(false);
            // Never retain a backup encrypted with the previous master password.
            File.Copy(VaultPath, _backupPath, true);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Lock()
    {
        if (_key is not null)
        {
            CryptographicOperations.ZeroMemory(_key);
            _key = null;
        }

        if (_salt is not null)
        {
            CryptographicOperations.ZeroMemory(_salt);
            _salt = null;
        }
    }

    private async Task SaveCoreAsync(IReadOnlyCollection<CredentialEntry> entries)
    {
        EnsureUnlocked();
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(new VaultData
        {
            Entries = entries.Select(x => x.Clone()).ToList()
        });

        try
        {
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[TagSize];
            using (var aes = new AesGcm(_key!, TagSize))
                aes.Encrypt(nonce, plaintext, ciphertext, tag);

            var envelope = new VaultEnvelope
            {
                Version = CurrentVersion,
                Kdf = KdfName,
                Iterations = _iterations,
                Salt = Convert.ToBase64String(_salt!),
                Nonce = Convert.ToBase64String(nonce),
                Tag = Convert.ToBase64String(tag),
                Ciphertext = Convert.ToBase64String(ciphertext)
            };

            var encryptedBytes = JsonSerializer.SerializeToUtf8Bytes(envelope, new JsonSerializerOptions { WriteIndented = true });
            await WriteAtomicallyAsync(encryptedBytes).ConfigureAwait(false);
            CryptographicOperations.ZeroMemory(ciphertext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private async Task WriteAtomicallyAsync(byte[] encryptedBytes)
    {
        var directory = Path.GetDirectoryName(VaultPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = VaultPath + ".tmp";

        await using (var stream = new FileStream(
            temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096,
            FileOptions.WriteThrough | FileOptions.Asynchronous))
        {
            await stream.WriteAsync(encryptedBytes).ConfigureAwait(false);
            await stream.FlushAsync().ConfigureAwait(false);
        }

        if (File.Exists(VaultPath))
            File.Replace(temporaryPath, VaultPath, _backupPath, true);
        else
            File.Move(temporaryPath, VaultPath);
    }

    private static async Task<(VaultData Data, byte[] Key, byte[] Salt, int Iterations)?> TryDecryptFileAsync(
        string path,
        string password)
    {
        if (!File.Exists(path))
            return null;

        byte[]? key = null;
        byte[]? plaintext = null;
        try
        {
            var json = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
            var envelope = JsonSerializer.Deserialize<VaultEnvelope>(json);
            if (envelope is null || envelope.Version != CurrentVersion || envelope.Kdf != KdfName)
                return null;
            if (envelope.Iterations < 100_000 || envelope.Iterations > 10_000_000)
                return null;

            var salt = Convert.FromBase64String(envelope.Salt);
            var nonce = Convert.FromBase64String(envelope.Nonce);
            var tag = Convert.FromBase64String(envelope.Tag);
            var ciphertext = Convert.FromBase64String(envelope.Ciphertext);
            if (salt.Length < 16 || nonce.Length != NonceSize || tag.Length != TagSize)
                return null;

            key = DeriveKey(password, salt, envelope.Iterations);
            plaintext = new byte[ciphertext.Length];
            using (var aes = new AesGcm(key, TagSize))
                aes.Decrypt(nonce, ciphertext, tag, plaintext);

            var data = JsonSerializer.Deserialize<VaultData>(plaintext);
            if (data is null)
                return null;

            var resultKey = key;
            key = null;
            return (data, resultKey, salt, envelope.Iterations);
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
        finally
        {
            if (key is not null)
                CryptographicOperations.ZeroMemory(key);
            if (plaintext is not null)
                CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private static byte[] DeriveKey(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeySize);

    private void SetUnlockedState(byte[] key, byte[] salt, int iterations)
    {
        _salt = salt.ToArray();
        _iterations = iterations;
        ReplaceKey(key);
    }

    private void ReplaceKey(byte[] key)
    {
        if (_key is not null)
            CryptographicOperations.ZeroMemory(_key);
        _key = key;
    }

    private void EnsureUnlocked()
    {
        if (_key is null || _salt is null)
            throw new InvalidOperationException("The vault is locked.");
    }

    private static void ValidateMasterPassword(string password)
    {
        if (password.Length < 12)
            throw new ArgumentException("The master password must contain at least 12 characters.", nameof(password));
    }
}
