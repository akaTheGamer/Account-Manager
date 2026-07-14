using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AccountManager.Models;
using AccountManager.Services;
using AccountManager.ViewModels;

namespace AccountManager.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ISecureClipboardService _clipboard;
    private readonly IPasswordGenerator _generator;
    private readonly BrowserService _browser;
    private readonly InactivityService _inactivity;
    private readonly DispatcherTimer _revealTimer;

    public MainWindow(
        IVaultService vault,
        ICredentialRepository repository,
        ISecureClipboardService clipboard,
        IPasswordGenerator generator,
        BrowserService browser)
    {
        InitializeComponent();
        _clipboard = clipboard;
        _generator = generator;
        _browser = browser;
        _viewModel = new MainViewModel(vault, repository);
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModelPropertyChanged;
        _inactivity = new InactivityService(this, () => _viewModel.IsVaultOpen, LockVault);
        _revealTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        _revealTimer.Tick += (_, _) => HidePassword();
        UpdateView();
    }

    private async void CreateVaultClick(object sender, RoutedEventArgs e)
    {
        SetupError.Text = string.Empty;
        var result = await _viewModel.CreateVaultAsync(SetupPasswordBox.Password, SetupConfirmBox.Password);
        SetupPasswordBox.Clear();
        SetupConfirmBox.Clear();
        if (!result.Success) SetupError.Text = result.Error;
        else _inactivity.Reset();
    }

    private async void UnlockClick(object sender, RoutedEventArgs e) => await UnlockAsync();

    private async void UnlockPasswordKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await UnlockAsync();
        }
    }

    private async Task UnlockAsync()
    {
        UnlockError.Text = string.Empty;
        var result = await _viewModel.UnlockAsync(UnlockPasswordBox.Password);
        UnlockPasswordBox.Clear();
        if (!result.Success) UnlockError.Text = result.Error;
        else _inactivity.Reset();
    }

    private async void AddClick(object sender, RoutedEventArgs e)
    {
        var editor = new CredentialEditorWindow(new CredentialEntry(), true, _generator) { Owner = this };
        if (editor.ShowDialog() != true) return;
        var result = await _viewModel.SaveEntryAsync(editor.Result, true);
        if (!result.Success) ShowError(result.Error);
    }

    private async void EditClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedEntry is null) return;
        HidePassword();
        var editor = new CredentialEditorWindow(_viewModel.SelectedEntry, false, _generator) { Owner = this };
        if (editor.ShowDialog() != true) return;
        var result = await _viewModel.SaveEntryAsync(editor.Result, false);
        if (!result.Success) ShowError(result.Error);
    }

    private async void DeleteClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedEntry is null) return;
        var answer = MessageBox.Show(this,
            $"Delete '{_viewModel.SelectedEntry.Name}'? This cannot be undone.",
            "Delete account", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;
        HidePassword();
        var result = await _viewModel.DeleteSelectedAsync();
        if (!result.Success) ShowError(result.Error);
    }

    private void CopyUsernameClick(object sender, RoutedEventArgs e) => CopySelected(x => x.Username, "Username copied. Clipboard clears in 30 seconds.");
    private void CopyPasswordClick(object sender, RoutedEventArgs e) => CopySelected(x => x.Password, "Password copied. Clipboard clears in 30 seconds.");

    private void CopySelected(Func<CredentialEntry, string> selector, string message)
    {
        if (_viewModel.SelectedEntry is null) return;
        try
        {
            _clipboard.Copy(selector(_viewModel.SelectedEntry));
            _viewModel.StatusMessage = message;
        }
        catch (Exception)
        {
            ShowError("The clipboard is busy. Try copying again.");
        }
    }

    private void RevealClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedEntry is null) return;
        if (PasswordDisplay.Text == "••••••••••••")
        {
            PasswordDisplay.Text = _viewModel.SelectedEntry.Password;
            if (sender is System.Windows.Controls.Button button) button.Content = "Hide";
            _revealTimer.Stop();
            _revealTimer.Start();
        }
        else HidePassword();
    }

    private void HidePassword()
    {
        _revealTimer.Stop();
        PasswordDisplay.Text = "••••••••••••";
        RevealButton.Content = "Reveal";
    }

    private void OpenWebsiteClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedEntry is null) return;
        try { _browser.Open(_viewModel.SelectedEntry.WebsiteUrl); }
        catch (Exception) { ShowError("The website could not be opened."); }
    }

    private void VaultLocationClick(object sender, RoutedEventArgs e)
    {
        try { _browser.ShowVaultFile(_viewModel.VaultPath); }
        catch (Exception) { ShowError("The vault folder could not be opened."); }
    }

    private async void ChangePasswordClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ChangeMasterPasswordWindow { Owner = this };
        if (dialog.ShowDialog() != true) return;
        var result = await _viewModel.ChangeMasterPasswordAsync(dialog.CurrentPassword, dialog.NewPassword, dialog.Confirmation);
        if (!result.Success) ShowError(result.Error);
    }

    private void LockClick(object sender, RoutedEventArgs e) => LockVault();

    private void LockVault()
    {
        HidePassword();
        _clipboard.ClearIfOwned();
        _viewModel.Lock();
    }

    private void ViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Screen)) UpdateView();
        if (e.PropertyName == nameof(MainViewModel.SelectedEntry)) HidePassword();
        if (e.PropertyName == nameof(MainViewModel.IsBusy))
            BusyOverlay.Visibility = _viewModel.IsBusy ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateView()
    {
        SetupView.Visibility = _viewModel.Screen == AppScreen.Setup ? Visibility.Visible : Visibility.Collapsed;
        UnlockView.Visibility = _viewModel.Screen == AppScreen.Unlock ? Visibility.Visible : Visibility.Collapsed;
        VaultView.Visibility = _viewModel.Screen == AppScreen.Vault ? Visibility.Visible : Visibility.Collapsed;
        if (_viewModel.Screen == AppScreen.Setup) SetupPasswordBox.Focus();
        else if (_viewModel.Screen == AppScreen.Unlock) UnlockPasswordBox.Focus();
        else SearchBox.Focus();
    }

    private void ShowError(string? message) => MessageBox.Show(this, message ?? "Something went wrong.", "Account Manager", MessageBoxButton.OK, MessageBoxImage.Error);

    protected override void OnClosed(EventArgs e)
    {
        _inactivity.Dispose();
        _clipboard.ClearIfOwned();
        _viewModel.Lock();
        base.OnClosed(e);
    }
}
