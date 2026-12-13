using System.Windows;
using Hotel.Data;
using Hotel.Data.Services;

namespace Hotel.BackOffice;

public partial class App : Application
{
    public static Hotel.Data.Models.User CurrentUser { get; set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DbInitializer.Seed();
        DispatcherUnhandledException += (s, ex) =>
        {
            AppLogger.Error("Exception non gérée", ex.Exception);
            MessageBox.Show(ex.Exception.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };
    }
}
