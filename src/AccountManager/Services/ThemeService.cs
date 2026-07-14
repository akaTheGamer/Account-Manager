using System.Windows;
using Microsoft.Win32;

namespace AccountManager.Services;

public sealed class ThemeService : IDisposable
{
    private const string ThemeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public void Start()
    {
        ApplyTheme();
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
    }

    private static void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        var application = Application.Current;
        if (application is null) return;
        application.Dispatcher.BeginInvoke(ApplyTheme);
    }

    private static void ApplyTheme()
    {
        var useLight = true;
        using (var key = Registry.CurrentUser.OpenSubKey(ThemeKey))
            useLight = (key?.GetValue("AppsUseLightTheme") as int? ?? 1) != 0;

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var existing = dictionaries.FirstOrDefault(x =>
            x.Source?.OriginalString.EndsWith("Light.xaml", StringComparison.OrdinalIgnoreCase) == true ||
            x.Source?.OriginalString.EndsWith("Dark.xaml", StringComparison.OrdinalIgnoreCase) == true);
        if (existing is not null)
            dictionaries.Remove(existing);
        dictionaries.Insert(0, new ResourceDictionary
        {
            Source = new Uri(useLight ? "Themes/Light.xaml" : "Themes/Dark.xaml", UriKind.Relative)
        });
    }

    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
}
