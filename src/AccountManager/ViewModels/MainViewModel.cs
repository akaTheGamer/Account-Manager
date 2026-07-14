using System.Collections.ObjectModel;
using AccountManager.Models;
using AccountManager.Services;

namespace AccountManager.ViewModels;

public enum AppScreen { Setup, Unlock, Vault }

public sealed class MainViewModel : ObservableObject
{
    private readonly IVaultService _vault;
    private readonly ICredentialRepository _repository;
    private AppScreen _screen;
    private string _searchText = string.Empty;
    private CredentialEntry? _selectedEntry;
    private string _statusMessage = string.Empty;
    private bool _isBusy;

    public MainViewModel(IVaultService vault, ICredentialRepository repository)
    {
        _vault = vault;
        _repository = repository;
        _screen = vault.Exists ? AppScreen.Unlock : AppScreen.Setup;
        VaultPath = vault.VaultPath;
    }

    public ObservableCollection<CredentialEntry> VisibleEntries { get; } = [];
    public string VaultPath { get; }

    public AppScreen Screen
    {
        get => _screen;
        private set { if (SetProperty(ref _screen, value)) OnPropertyChanged(nameof(IsVaultOpen)); }
    }

    public bool IsVaultOpen => Screen == AppScreen.Vault;

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) RefreshEntries(); }
    }

    public CredentialEntry? SelectedEntry
    {
        get => _selectedEntry;
        set => SetProperty(ref _selectedEntry, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public async Task<(bool Success, string? Error)> CreateVaultAsync(string password, string confirmation)
    {
        if (password.Length < 12)
            return (false, "The master password must contain at least 12 characters.");
        if (password != confirmation)
            return (false, "The master passwords do not match.");

        var result = await RunBusyAsync(async () =>
        {
            await _vault.CreateAsync(password, Array.Empty<CredentialEntry>());
            _repository.Clear();
            Screen = AppScreen.Vault;
            RefreshEntries();
            StatusMessage = "Your encrypted vault is ready.";
        });
        return (result.Success, result.Error?.Message);
    }

    public async Task<(bool Success, string? Error)> UnlockAsync(string password)
    {
        if (string.IsNullOrEmpty(password))
            return (false, "Enter your master password.");

        var recovered = false;
        var result = await RunBusyAsync(async () =>
        {
            var unlock = await _vault.UnlockAsync(password);
            if (!unlock.Success)
                throw new InvalidMasterPasswordException();
            recovered = unlock.RecoveredFromBackup;
            _repository.ReplaceAll(unlock.Entries);
            SearchText = string.Empty;
            Screen = AppScreen.Vault;
            RefreshEntries();
            StatusMessage = recovered
                ? "The latest valid encrypted backup was recovered. Save an entry to repair the primary vault."
                : "Vault unlocked.";
        });

        return result.Error is InvalidMasterPasswordException
            ? (false, "The master password is incorrect or the vault cannot be opened.")
            : (result.Success, result.Error?.Message);
    }

    public async Task<(bool Success, string? Error)> SaveEntryAsync(CredentialEntry entry, bool isNew)
    {
        if (!CredentialValidator.TryValidateAndNormalize(entry, out var validationError))
            return (false, validationError);

        entry.ModifiedAt = DateTimeOffset.UtcNow;
        if (isNew)
        {
            entry.Id = Guid.NewGuid();
            entry.CreatedAt = entry.ModifiedAt;
            _repository.Add(entry);
        }
        else
        {
            _repository.Update(entry);
        }

        var result = await RunBusyAsync(() => _vault.SaveAsync(_repository.All));
        if (!result.Success)
        {
            // Re-read the encrypted vault on the next unlock instead of leaving uncertain in-memory state.
            Lock();
            return (false, result.Error?.Message ?? "The vault could not be saved.");
        }

        RefreshEntries(entry.Id);
        StatusMessage = isNew ? "Account added." : "Changes saved.";
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteSelectedAsync()
    {
        if (SelectedEntry is null)
            return (false, "Select an account first.");
        var id = SelectedEntry.Id;
        if (!_repository.Delete(id))
            return (false, "The selected account no longer exists.");

        var result = await RunBusyAsync(() => _vault.SaveAsync(_repository.All));
        if (!result.Success)
        {
            Lock();
            return (false, result.Error?.Message ?? "The vault could not be saved.");
        }

        RefreshEntries();
        StatusMessage = "Account deleted.";
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ChangeMasterPasswordAsync(
        string currentPassword, string newPassword, string confirmation)
    {
        if (newPassword.Length < 12)
            return (false, "The new master password must contain at least 12 characters.");
        if (newPassword != confirmation)
            return (false, "The new master passwords do not match.");

        var changed = false;
        var result = await RunBusyAsync(async () =>
        {
            changed = await _vault.ChangeMasterPasswordAsync(currentPassword, newPassword, _repository.All);
            if (!changed)
                throw new InvalidMasterPasswordException();
            StatusMessage = "Master password changed.";
        });
        return result.Error is InvalidMasterPasswordException
            ? (false, "The current master password is incorrect.")
            : (result.Success, result.Error?.Message);
    }

    public void Lock()
    {
        _vault.Lock();
        _repository.Clear();
        VisibleEntries.Clear();
        SelectedEntry = null;
        SearchText = string.Empty;
        StatusMessage = string.Empty;
        Screen = AppScreen.Unlock;
    }

    private void RefreshEntries(Guid? selectId = null)
    {
        VisibleEntries.Clear();
        foreach (var entry in _repository.Search(SearchText))
            VisibleEntries.Add(entry);
        SelectedEntry = selectId.HasValue
            ? VisibleEntries.FirstOrDefault(x => x.Id == selectId.Value)
            : VisibleEntries.FirstOrDefault();
    }

    private async Task<(bool Success, Exception? Error)> RunBusyAsync(Func<Task> operation)
    {
        IsBusy = true;
        try
        {
            await operation();
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private sealed class InvalidMasterPasswordException : Exception;
}
