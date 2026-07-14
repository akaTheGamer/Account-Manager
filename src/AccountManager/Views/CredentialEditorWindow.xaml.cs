using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using AccountManager.Models;
using AccountManager.Services;

namespace AccountManager.Views;

public partial class CredentialEditorWindow : Window
{
    private readonly IPasswordGenerator _generator;
    private bool _syncing;
    public CredentialEntry Result { get; }

    public CredentialEditorWindow(CredentialEntry entry, bool isNew, IPasswordGenerator generator)
    {
        InitializeComponent();
        _generator = generator;
        Result = entry.Clone();
        Heading.Text = isNew ? "Add account" : "Edit account";
        Title = Heading.Text;
        NameBox.Text = Result.Name;
        WebsiteBox.Text = Result.WebsiteUrl;
        UsernameBox.Text = Result.Username;
        PasswordBox.Password = Result.Password;
        NotesBox.Text = Result.Notes ?? string.Empty;
        UpdateStrength(Result.Password);
    }

    private string CurrentPassword => RevealCheck.IsChecked == true ? VisiblePasswordBox.Text : PasswordBox.Password;

    private void RevealChanged(object sender, RoutedEventArgs e)
    {
        _syncing = true;
        if (RevealCheck.IsChecked == true)
        {
            VisiblePasswordBox.Text = PasswordBox.Password;
            PasswordBox.Visibility = Visibility.Collapsed;
            VisiblePasswordBox.Visibility = Visibility.Visible;
        }
        else
        {
            PasswordBox.Password = VisiblePasswordBox.Text;
            VisiblePasswordBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
        }
        _syncing = false;
    }

    private void PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!_syncing) UpdateStrength(PasswordBox.Password);
    }

    private void VisiblePasswordChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (!_syncing) UpdateStrength(VisiblePasswordBox.Text);
    }

    private void GenerateClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!int.TryParse(LengthBox.Text, out var length)) length = 20;
            var generated = _generator.Generate(new PasswordGenerationOptions(
                length, UpperCheck.IsChecked == true, LowerCheck.IsChecked == true,
                DigitCheck.IsChecked == true, SymbolCheck.IsChecked == true));
            if (RevealCheck.IsChecked == true) VisiblePasswordBox.Text = generated;
            else PasswordBox.Password = generated;
            ErrorText.Text = string.Empty;
        }
        catch (ArgumentException ex) { ErrorText.Text = ex.Message; }
    }

    private void SaveClick(object sender, RoutedEventArgs e)
    {
        Result.Name = NameBox.Text;
        Result.WebsiteUrl = WebsiteBox.Text;
        Result.Username = UsernameBox.Text;
        Result.Password = CurrentPassword;
        Result.Notes = NotesBox.Text;
        if (!CredentialValidator.TryValidateAndNormalize(Result, out var error))
        {
            ErrorText.Text = error;
            return;
        }
        DialogResult = true;
    }

    private void UpdateStrength(string password) => StrengthText.Text = _generator.DescribeStrength(password);
    private void LengthInput(object sender, TextCompositionEventArgs e) => e.Handled = !Regex.IsMatch(e.Text, "^[0-9]+$");
}
