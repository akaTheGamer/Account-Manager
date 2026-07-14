using System.Windows;
using AccountManager.Services;
using AccountManager.Views;

namespace AccountManager;

public partial class App : Application
{
    private ThemeService? _themeService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _themeService = new ThemeService();
        _themeService.Start();

        var vault = new VaultService();
        var clipboard = new SecureClipboardService();
        var repository = new CredentialRepository();
        var generator = new PasswordGenerator();
        var browser = new BrowserService();

        var window = new MainWindow(vault, repository, clipboard, generator, browser);
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _themeService?.Dispose();
        base.OnExit(e);
    }
}
