using AccountManager.Models;

namespace AccountManager.Services;

public interface IVaultService
{
    bool Exists { get; }
    bool IsUnlocked { get; }
    string VaultPath { get; }
    Task CreateAsync(string masterPassword, IReadOnlyCollection<CredentialEntry> entries);
    Task<(bool Success, IReadOnlyList<CredentialEntry> Entries, bool RecoveredFromBackup)> UnlockAsync(string masterPassword);
    Task SaveAsync(IReadOnlyCollection<CredentialEntry> entries);
    Task<bool> ChangeMasterPasswordAsync(string currentPassword, string newPassword, IReadOnlyCollection<CredentialEntry> entries);
    void Lock();
}
