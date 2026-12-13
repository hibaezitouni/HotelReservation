using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Hotel.Data;
using Hotel.Data.Models;
using Hotel.Data.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.IO;
namespace Hotel.BackOffice;

public static class Pages
{
    // ---------------------------------------------------------------- Clients
    public static FrameworkElement Clients()
    {
        var ex = new DataExchangeService();
        var page = new CrudPage<ClientRow>();
        page.Load = (s, f, p, n) =>
        {
            using var db = new HotelDbContext();
            var q = db.Clients.AsQueryable();
            if (s != "") q = q.Where(c => c.FullName.Contains(s) || c.Email.Contains(s) || c.Phone.Contains(s));
            var rows = q.OrderBy(c => c.FullName).Select(c => new ClientRow
            { Id = c.Id, Nom = c.FullName, Email = c.Email, Telephone = c.Phone, CIN = c.Cin, CompteWeb = c.PasswordHash != "" });
            return Paging.Page(rows, p, n);
        };
        page.Add = () =>
        {
            var f = new List<Field> { new("Nom complet"), new("Email"), new("Téléphone"), new("CIN") };
            if (!FormDialog.Show("Nouveau client", f)) return;
            Require(f[0].Value, "Le nom est obligatoire."); Require(f[1].Value, "L'email est obligatoire.");
            using var db = new HotelDbContext();
            if (db.Clients.Any(c => c.Email == f[1].Value)) throw new ArgumentException("Un client avec cet email existe déjà.");
            db.Clients.Add(new Client { FullName = f[0].Value, Email = f[1].Value, Phone = f[2].Value, Cin = f[3].Value });
            db.SaveChanges();
            AppLogger.Info("Client ajouté : " + f[1].Value);
        };
        page.Edit = row =>
        {
            using var db = new HotelDbContext();
            var c = db.Clients.Find(row.Id);
            var f = new List<Field> { new("Nom complet", c.FullName), new("Email", c.Email), new("Téléphone", c.Phone), new("CIN", c.Cin) };
            if (!FormDialog.Show("Modifier le client", f)) return;
            Require(f[0].Value, "Le nom est obligatoire.");
            c.FullName = f[0].Value; c.Email = f[1].Value; c.Phone = f[2].Value; c.Cin = f[3].Value;
            db.SaveChanges();
        };
        page.Delete = row =>
        {
            if (MessageBox.Show($"Supprimer le client {row.Nom} ?", "Confirmation", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            using var db = new HotelDbContext();
            if (db.Reservations.Any(r => r.ClientId == row.Id)) throw new InvalidOperationException("Ce client a des réservations : suppression impossible.");
            db.Clients.Remove(db.Clients.Find(row.Id));
            db.SaveChanges();
            AppLogger.Info("Client supprimé : " + row.Email);
        };
        page.GlobalActions.Add(("Export CSV", () =>
        {
            var d = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "clients.csv" };
            if (d.ShowDialog() == true) { ex.ExportClientsCsv(d.FileName); MessageBox.Show("Export terminé."); }
        }));
        page.GlobalActions.Add(("Export Excel", () =>
        {
            var d = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "clients.xlsx" };
            if (d.ShowDialog() == true) { ex.ExportClientsExcel(d.FileName); MessageBox.Show("Export terminé."); }
        }));
        page.GlobalActions.Add(("Importer (CSV / Excel)", () =>
        {
            var d = new OpenFileDialog { Filter = "CSV ou Excel|*.csv;*.xlsx" };
            if (d.ShowDialog() != true) return;
            var (added, skipped) = ex.ImportClients(d.FileName);
            MessageBox.Show($"{added} client(s) importé(s), {skipped} ignoré(s) (doublons ou lignes invalides).");
        }));
        return page.Build();
    }

    // ------------------------------------------------------- Types de chambres
    public static FrameworkElement RoomTypes()
    {
        var page = new CrudPage<RoomTypeRow>();
        page.Load = (s, f, p, n) =>
        {
            using var db = new HotelDbContext();
            var q = db.RoomTypes.AsQueryable();
            if (s != "") q = q.Where(t => t.Name.Contains(s) || t.Description.Contains(s));
            return Paging.Page(q.OrderBy(t => t.PricePerNight).Select(t => new RoomTypeRow
            { Id = t.Id, Nom = t.Name, Description = t.Description, PrixParNuit = t.PricePerNight, Capacite = t.Capacity, Image = t.ImagePath }), p, n);
        };
        page.Add = () => EditType(null);
        page.Edit = row => EditType(row.Id);
        page.Delete = row =>
        {
            using var db = new HotelDbContext();
            if (db.Rooms.Any(r => r.RoomTypeId == row.Id)) throw new InvalidOperationException("Des chambres utilisent ce type.");
            db.RoomTypes.Remove(db.RoomTypes.Find(row.Id));
            db.SaveChanges();
        };
        return page.Build();
    }

    private static void EditType(int? id)
    {
        using var db = new HotelDbContext();
        var t = id == null ? new RoomType() : db.RoomTypes.Find(id.Value);
        var f = new List<Field>
        {
            new("Nom", t.Name), new("Description", t.Description),
            new("Prix par nuit (DH)", t.PricePerNight.ToString()), new("Capacité (personnes)", t.Capacity.ToString()),
            new("Image") { IsFile = true, Value = t.ImagePath }
        };
        if (!FormDialog.Show(id == null ? "Nouveau type de chambre" : "Modifier le type", f)) return;
        Require(f[0].Value, "Le nom est obligatoire.");
        if (!double.TryParse(f[2].Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var price) || price <= 0)
            throw new ArgumentException("Prix invalide.");
        if (!int.TryParse(f[3].Value, out var cap) || cap <= 0) throw new ArgumentException("Capacité invalide.");
        t.Name = f[0].Value; t.Description = f[1].Value; t.PricePerNight = price; t.Capacity = cap; t.ImagePath = f[4].Value;
        if (id == null) db.RoomTypes.Add(t);
        db.SaveChanges();
    }

    // ---------------------------------------------------------------- Chambres
    public static FrameworkElement Rooms()
    {
        var page = new CrudPage<RoomRow> { Filters = new[] { "Opérationnelle", "Maintenance" }, FilterLabel = "État :" };
        page.Load = (s, f, p, n) =>
        {
            using var db = new HotelDbContext();
            var q = db.Rooms.AsQueryable();
            if (s != "") q = q.Where(r => r.Number.Contains(s) || r.RoomType.Name.Contains(s));
            if (f == "Opérationnelle") q = q.Where(r => r.IsOperational);
            if (f == "Maintenance") q = q.Where(r => !r.IsOperational);
            return Paging.Page(q.OrderBy(r => r.Number).Select(r => new RoomRow
            { Id = r.Id, Numero = r.Number, Etage = r.Floor, Type = r.RoomType.Name, Operationnelle = r.IsOperational }), p, n);
        };
        page.Add = () => EditRoom(null);
        page.Edit = row => EditRoom(row.Id);
        page.Delete = row =>
        {
            using var db = new HotelDbContext();
            if (db.Reservations.Any(r => r.RoomId == row.Id)) throw new InvalidOperationException("Cette chambre a des réservations.");
            db.Rooms.Remove(db.Rooms.Find(row.Id));
            db.SaveChanges();
        };
        return page.Build();
    }

    private static void EditRoom(int? id)
    {
        using var db = new HotelDbContext();
        var r = id == null ? new Room() : db.Rooms.Find(id.Value);
        var types = db.RoomTypes.OrderBy(t => t.Name).ToList();
        string current = types.Where(t => t.Id == r.RoomTypeId).Select(t => $"{t.Id} - {t.Name}").FirstOrDefault() ?? "";
        var f = new List<Field>
        {
            new("Numéro", r.Number), new("Étage", r.Floor.ToString()),
            new("Type de chambre") { Choices = types.Select(t => $"{t.Id} - {t.Name}").ToArray(), Value = current },
            new("État") { Choices = new[] { "Opérationnelle", "Maintenance" }, Value = r.IsOperational || id == null ? "Opérationnelle" : "Maintenance" }
        };
        if (!FormDialog.Show(id == null ? "Nouvelle chambre" : "Modifier la chambre", f)) return;
        Require(f[0].Value, "Le numéro est obligatoire.");
        if (db.Rooms.Any(x => x.Number == f[0].Value && x.Id != r.Id)) throw new ArgumentException("Ce numéro de chambre existe déjà.");
        r.Number = f[0].Value; r.Floor = int.TryParse(f[1].Value, out var fl) ? fl : 0;
        r.RoomTypeId = FormDialog.IdOf(f[2].Value); r.IsOperational = f[3].Value == "Opérationnelle";
        if (id == null) db.Rooms.Add(r);
        db.SaveChanges();
    }

    // ------------------------------------------------------------ Disponibilité
    public static FrameworkElement Availability()
    {
        var root = new DockPanel { Margin = new Thickness(8) };
        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(bar, Dock.Top);
        var from = new DatePicker { SelectedDate = DateTime.Today, Margin = new Thickness(0, 0, 8, 0) };
        var to = new DatePicker { SelectedDate = DateTime.Today.AddDays(1), Margin = new Thickness(0, 0, 8, 0) };
        var type = new ComboBox { Width = 160, Margin = new Thickness(0, 0, 8, 0) };
        using (var db = new HotelDbContext())
            type.ItemsSource = new[] { "Tous les types" }.Concat(db.RoomTypes.ToList().Select(t => $"{t.Id} - {t.Name}")).ToList();
        type.SelectedIndex = 0;
        var grid = new DataGrid { IsReadOnly = true, AutoGenerateColumns = true, CanUserAddRows = false };
        var btn = new Button { Content = "Voir les chambres libres", Padding = new Thickness(10, 4, 10, 4) };
        btn.Click += (s, e) =>
        {
            if (from.SelectedDate == null || to.SelectedDate == null || to.SelectedDate <= from.SelectedDate)
            { MessageBox.Show("Dates invalides."); return; }
            int? typeId = type.SelectedIndex > 0 ? FormDialog.IdOf((string)type.SelectedItem) : null;
            grid.ItemsSource = new ReservationService().FindAvailableRooms(from.SelectedDate.Value, to.SelectedDate.Value, typeId)
                .Select(r => new { Numero = r.Number, Etage = r.Floor, Type = r.RoomType.Name, PrixParNuit = r.RoomType.PricePerNight }).ToList();
        };
        bar.Children.Add(new TextBlock { Text = "Du ", VerticalAlignment = VerticalAlignment.Center });
        bar.Children.Add(from);
        bar.Children.Add(new TextBlock { Text = "au ", VerticalAlignment = VerticalAlignment.Center });
        bar.Children.Add(to); bar.Children.Add(type); bar.Children.Add(btn);
        root.Children.Add(bar); root.Children.Add(grid);
        return root;
    }

    // ------------------------------------------------------------ Réservations
    public static FrameworkElement Reservations()
    {
        var svc = new ReservationService();
        var page = new CrudPage<ReservationRow>
        {
            Filters = Enum.GetNames<ReservationStatus>(), FilterLabel = "Statut :",
            DeleteLabel = "Annuler la réservation"
        };
        page.Load = (s, f, p, n) =>
        {
            using var db = new HotelDbContext();
            var q = db.Reservations.AsQueryable();
            if (s != "") q = q.Where(r => r.Reference.Contains(s) || r.Client.FullName.Contains(s) || r.Room.Number.Contains(s));
            if (f != null) { var st = Enum.Parse<ReservationStatus>(f); q = q.Where(r => r.Status == st); }
            var rows = q.OrderByDescending(r => r.CreatedAt).Select(r => new ReservationRow
            {
                Id = r.Id, Reference = r.Reference, Client = r.Client.FullName, Chambre = r.Room.Number,
                Arrivee = r.CheckIn, Depart = r.CheckOut, Statut = r.Status.ToString(), Total = r.TotalAmount,
                Paye = r.Payments.Sum(x => (double?)x.Amount) ?? 0
            });
            return Paging.Page(rows, p, n);
        };
        page.Add = () =>
        {
            using var db = new HotelDbContext();
            var clients = db.Clients.OrderBy(c => c.FullName).ToList().Select(c => c.Id + " - " + c.FullName).ToArray();
            var types = new[] { "Tous les types" }.Concat(db.RoomTypes.ToList().Select(t => t.Id + " - " + t.Name)).ToArray();
            var f1 = new List<Field>
            {
                new("Client") { Choices = clients }, new("Date d'arrivée") { IsDate = true, Value = DateTime.Today.ToString("yyyy-MM-dd") },
                new("Date de départ") { IsDate = true, Value = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd") },
                new("Type de chambre") { Choices = types }
            };
            if (clients.Length == 0) throw new InvalidOperationException("Ajoutez d'abord un client.");
            if (!FormDialog.Show("Nouvelle réservation (1/2)", f1)) return;
            var ci = DateTime.Parse(f1[1].Value); var co = DateTime.Parse(f1[2].Value);
            if (co <= ci) throw new ArgumentException("La date de départ doit être postérieure à l'arrivée.");
            int? typeId = f1[3].Value == "Tous les types" ? null : FormDialog.IdOf(f1[3].Value);
            var free = svc.FindAvailableRooms(ci, co, typeId);
            if (free.Count == 0) throw new InvalidOperationException("Aucune chambre disponible pour ces dates.");
            var f2 = new List<Field> { new("Chambre disponible")
                { Choices = free.Select(r => $"{r.Id} - Chambre {r.Number} ({r.RoomType.Name}, {r.RoomType.PricePerNight:0} DH/nuit)").ToArray() } };
            if (!FormDialog.Show("Nouvelle réservation (2/2)", f2)) return;
            var res = svc.Create(FormDialog.IdOf(f1[0].Value), FormDialog.IdOf(f2[0].Value), ci, co, ReservationStatus.Confirmed);
            MessageBox.Show($"Réservation {res.Reference} créée. Total : {res.TotalAmount:0.00} DH.");
        };
        page.Delete = row =>
        {
            if (MessageBox.Show($"Annuler la réservation {row.Reference} ?", "Confirmation", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                svc.ChangeStatus(row.Id, ReservationStatus.Cancelled);
        };
        page.RowActions.Add(("Changer le statut", row =>
        {
            var f = new List<Field> { new("Nouveau statut") { Choices = Enum.GetNames<ReservationStatus>(), Value = row.Statut } };
            if (FormDialog.Show("Statut de " + row.Reference, f)) svc.ChangeStatus(row.Id, Enum.Parse<ReservationStatus>(f[0].Value));
        }));
        
page.RowActions.Add(("Bon PDF + QR Code", (Action<ReservationRow>)(row =>
{
    var d = new SaveFileDialog
    {
        Filter = "PDF|*.pdf",
        FileName = $"Bon_{row.Reference}.pdf"
    };

    if (d.ShowDialog() != true) return;

    var pdf = new PdfService().BuildVoucher(svc.GetFull(row.Id));

    File.WriteAllBytes(d.FileName, pdf);

    AppLogger.Info("Bon de réservation édité : " + row.Reference);

    Process.Start(new ProcessStartInfo(d.FileName)
    {
        UseShellExecute = true
    });
})));

        page.RowActions.Add(("Envoyer par email", async row =>
        {
            try
            {
                var r = svc.GetFull(row.Id);
                byte[] pdf = new PdfService().BuildVoucher(r);
                string body = $"<h2>Confirmation de réservation {r.Reference}</h2><p>Bonjour {r.Client.FullName},</p>" +
                              $"<p>Chambre {r.Room.Number} du {r.CheckIn:dd/MM/yyyy} au {r.CheckOut:dd/MM/yyyy}. Total : {r.TotalAmount:0.00} DH.</p>" +
                              "<p>Votre bon de réservation est joint à ce message.</p>";
                await new EmailService().SendAsync(r.Client.Email, "Confirmation de réservation " + r.Reference, body, $"Bon_{r.Reference}.pdf", pdf);
                MessageBox.Show("Email envoyé (voir le fichier de logs si le SMTP n'est pas configuré).");
            }
            catch (Exception ex) { AppLogger.Error("Envoi email", ex); MessageBox.Show(ex.Message); }
        }));
        return page.Build();
    }

    // ---------------------------------------------------------------- Paiements
    public static FrameworkElement Payments()
    {
        var page = new CrudPage<PaymentRow> { Filters = Enum.GetNames<PaymentMethod>(), FilterLabel = "Mode :" };
        page.Load = (s, f, p, n) =>
        {
            using var db = new HotelDbContext();
            var q = db.Payments.AsQueryable();
            if (s != "") q = q.Where(x => x.Reservation.Reference.Contains(s) || x.Reservation.Client.FullName.Contains(s));
            if (f != null) { var m = Enum.Parse<PaymentMethod>(f); q = q.Where(x => x.Method == m); }
            return Paging.Page(q.OrderByDescending(x => x.PaidAt).Select(x => new PaymentRow
            { Id = x.Id, Reference = x.Reservation.Reference, Client = x.Reservation.Client.FullName, Montant = x.Amount, Mode = x.Method.ToString(), Date = x.PaidAt }), p, n);
        };
        page.Add = () =>
        {
            using var db = new HotelDbContext();
            var open = db.Reservations.Include(r => r.Client).Include(r => r.Payments)
                .Where(r => r.Status != ReservationStatus.Cancelled).ToList()
                .Where(r => r.TotalAmount > r.Payments.Sum(x => x.Amount) + 0.001)
                .Select(r => $"{r.Id} - {r.Reference} ({r.Client.FullName}, reste {r.TotalAmount - r.Payments.Sum(x => x.Amount):0.00} DH)").ToArray();
            if (open.Length == 0) throw new InvalidOperationException("Aucune réservation avec un solde à payer.");
            var f = new List<Field> { new("Réservation") { Choices = open }, new("Montant (DH)"), new("Mode de paiement") { Choices = Enum.GetNames<PaymentMethod>() } };
            if (!FormDialog.Show("Nouveau paiement", f)) return;
            if (!double.TryParse(f[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var amount))
                throw new ArgumentException("Montant invalide.");
            new PaymentService().AddPayment(FormDialog.IdOf(f[0].Value), amount, Enum.Parse<PaymentMethod>(f[2].Value));
        };
        page.Delete = row =>
        {
            if (MessageBox.Show("Supprimer ce paiement ?", "Confirmation", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            using var db = new HotelDbContext();
            db.Payments.Remove(db.Payments.Find(row.Id));
            db.SaveChanges();
            AppLogger.Info($"Paiement #{row.Id} supprimé par {App.CurrentUser.Email}");
        };
        return page.Build();
    }

    // ------------------------------------------------------------- Utilisateurs
    public static FrameworkElement Users()
    {
        var page = new CrudPage<UserRow> { Filters = Enum.GetNames<UserRole>(), FilterLabel = "Rôle :" };
        page.Load = (s, f, p, n) =>
        {
            using var db = new HotelDbContext();
            var q = db.Users.AsQueryable();
            if (s != "") q = q.Where(u => u.FullName.Contains(s) || u.Email.Contains(s));
            if (f != null) { var r = Enum.Parse<UserRole>(f); q = q.Where(u => u.Role == r); }
            return Paging.Page(q.OrderBy(u => u.FullName).Select(u => new UserRow
            { Id = u.Id, Nom = u.FullName, Email = u.Email, Role = u.Role.ToString(), Actif = u.IsActive }), p, n);
        };
        page.Add = () => EditUser(null);
        page.Edit = row => EditUser(row.Id);
        page.Delete = row =>
        {
            if (row.Id == App.CurrentUser.Id) throw new InvalidOperationException("Vous ne pouvez pas supprimer votre propre compte.");
            if (MessageBox.Show($"Supprimer {row.Nom} ?", "Confirmation", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            using var db = new HotelDbContext();
            db.Users.Remove(db.Users.Find(row.Id));
            db.SaveChanges();
        };
        return page.Build();
    }

    private static void EditUser(int? id)
    {
        using var db = new HotelDbContext();
        var u = id == null ? new User() : db.Users.Find(id.Value);
        var f = new List<Field>
        {
            new("Nom complet", u.FullName), new("Email", u.Email),
            new("Rôle") { Choices = Enum.GetNames<UserRole>(), Value = u.Role.ToString() },
            new("Actif") { Choices = new[] { "Oui", "Non" }, Value = u.IsActive || id == null ? "Oui" : "Non" },
            new(id == null ? "Mot de passe" : "Nouveau mot de passe (laisser vide pour conserver)") { IsPassword = true }
        };
        if (!FormDialog.Show(id == null ? "Nouvel utilisateur" : "Modifier l'utilisateur", f)) return;
        Require(f[0].Value, "Le nom est obligatoire."); Require(f[1].Value, "L'email est obligatoire.");
        if (id == null && f[4].Value.Length < 6) throw new ArgumentException("Mot de passe : 6 caractères minimum.");
        if (db.Users.Any(x => x.Email == f[1].Value && x.Id != u.Id)) throw new ArgumentException("Cet email existe déjà.");
        u.FullName = f[0].Value; u.Email = f[1].Value; u.Role = Enum.Parse<UserRole>(f[2].Value); u.IsActive = f[3].Value == "Oui";
        if (f[4].Value != "") u.PasswordHash = PasswordHasher.Hash(f[4].Value);
        if (id == null) db.Users.Add(u);
        db.SaveChanges();
        AppLogger.Info($"Utilisateur {(id == null ? "créé" : "modifié")} : {u.Email}");
    }

    // ---------------------------------------------------------- Tableau de bord
    public static FrameworkElement Dashboard()
    {
        var scroll = new ScrollViewer();
        var panel = new StackPanel { Margin = new Thickness(16) };
        scroll.Content = panel;

        void Fill()
        {
            panel.Children.Clear();
            var d = new DashboardService().Load();
            var refresh = new Button { Content = "Actualiser", HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 4, 10, 4) };
            refresh.Click += (s, e) => Fill();
            panel.Children.Add(refresh);

            var cards = new WrapPanel { Margin = new Thickness(0, 12, 0, 12) };
            void Card(string value, string label)
            {
                var b = new Border { BorderBrush = (System.Windows.Media.Brush)Application.Current.Resources["Brand"], BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(6), Padding = new Thickness(16, 10, 16, 10), Margin = new Thickness(0, 0, 12, 12), MinWidth = 150 };
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = value, FontSize = 26, FontWeight = FontWeights.Bold });
                sp.Children.Add(new TextBlock { Text = label });
                b.Child = sp; cards.Children.Add(b);
            }
            Card(d.Clients.ToString(), "Clients");
            Card(d.Rooms.ToString(), "Chambres opérationnelles");
            Card(d.ActiveReservations.ToString(), "Réservations actives");
            Card(d.OccupancyRate + " %", "Taux d'occupation (aujourd'hui)");
            Card(d.RevenueThisMonth.ToString("0.00") + " DH", "Revenus du mois");
            panel.Children.Add(cards);

            panel.Children.Add(new TextBlock { Text = "Revenus des 6 derniers mois", FontWeight = FontWeights.Bold, FontSize = 15, Margin = new Thickness(0, 0, 0, 6) });
            double max = Math.Max(1, d.RevenueByMonth.Max(x => x.Total));
            foreach (var (month, total) in d.RevenueByMonth)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
                row.Children.Add(new TextBlock { Text = month, Width = 70 });
                row.Children.Add(new Border { Width = Math.Max(2, 400 * total / max), Height = 16, Background = (System.Windows.Media.Brush)Application.Current.Resources["Brand"] });
                row.Children.Add(new TextBlock { Text = "  " + total.ToString("0.00") + " DH" });
                panel.Children.Add(row);
            }

            panel.Children.Add(new TextBlock { Text = "Alertes", FontWeight = FontWeights.Bold, FontSize = 15, Margin = new Thickness(0, 16, 0, 6) });
            foreach (var a in d.Alerts)
                panel.Children.Add(new TextBlock { Text = "⚠ " + a, Margin = new Thickness(0, 2, 0, 2), Foreground = System.Windows.Media.Brushes.DarkOrange });
        }
        Fill();
        return scroll;
    }

    private static void Require(string value, string message)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException(message);
    }
}
