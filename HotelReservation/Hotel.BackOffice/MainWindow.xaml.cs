using System.Windows;
using System.Windows.Controls;
using Hotel.Data.Models;

namespace Hotel.BackOffice;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var u = App.CurrentUser;
        UserText.Text = $"Hôtel — Back-office   |   {u.FullName} ({u.Role})";

        Tabs.Items.Add(new TabItem { Header = "Tableau de bord", Content = Pages.Dashboard() });
        Tabs.Items.Add(new TabItem { Header = "Réservations", Content = Pages.Reservations() });
        Tabs.Items.Add(new TabItem { Header = "Paiements", Content = Pages.Payments() });
        Tabs.Items.Add(new TabItem { Header = "Clients", Content = Pages.Clients() });
        Tabs.Items.Add(new TabItem { Header = "Types de chambres", Content = Pages.RoomTypes() });
        Tabs.Items.Add(new TabItem { Header = "Chambres", Content = Pages.Rooms() });
        Tabs.Items.Add(new TabItem { Header = "Disponibilité", Content = Pages.Availability() });
        if (u.Role == UserRole.Admin)   // la gestion des utilisateurs est réservée aux administrateurs
            Tabs.Items.Add(new TabItem { Header = "Utilisateurs", Content = Pages.Users() });
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentUser = null;
        new LoginWindow().Show();
        Close();
    }
}
