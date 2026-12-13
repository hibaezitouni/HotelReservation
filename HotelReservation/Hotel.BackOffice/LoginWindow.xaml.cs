using System.Windows;
using System.Windows.Input;
using Hotel.Data.Services;

namespace Hotel.BackOffice;

public partial class LoginWindow : Window
{
    public LoginWindow() { InitializeComponent(); }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Login_Click(sender, e);
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        var user = new AuthService().LoginUser(EmailBox.Text.Trim(), PasswordBox.Password);
        if (user == null) { ErrorText.Text = "Email ou mot de passe incorrect."; return; }
        App.CurrentUser = user;
        new MainWindow().Show();
        Close();
    }
}
