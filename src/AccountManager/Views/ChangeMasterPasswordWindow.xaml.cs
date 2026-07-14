using System.Windows;

namespace AccountManager.Views;

public partial class ChangeMasterPasswordWindow : Window
{
    public string CurrentPassword => CurrentBox.Password;
    public string NewPassword => NewBox.Password;
    public string Confirmation => ConfirmBox.Password;

    public ChangeMasterPasswordWindow() => InitializeComponent();

    private void ChangeClick(object sender, RoutedEventArgs e)
    {
        if (NewPassword.Length < 12)
        {
            ErrorText.Text = "The new master password must contain at least 12 characters.";
            return;
        }
        if (NewPassword != Confirmation)
        {
            ErrorText.Text = "The new master passwords do not match.";
            return;
        }
        DialogResult = true;
    }
}
