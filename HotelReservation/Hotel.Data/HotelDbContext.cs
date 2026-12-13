using Hotel.Data.Models;
using Hotel.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data;

public static class DbConfig
{
    // Dossier partagé par le back-office et le front-office
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HotelReservation");
    public static string DbPath => Path.Combine(Folder, "hotel.db");
}

public class HotelDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        Directory.CreateDirectory(DbConfig.Folder);
        options.UseSqlite("Data Source=" + DbConfig.DbPath);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Client>().HasIndex(c => c.Email).IsUnique();
        b.Entity<Room>().HasIndex(r => r.Number).IsUnique();
        b.Entity<Reservation>().HasIndex(r => r.Reference).IsUnique();
    }
}

public static class DbInitializer
{
    public static void Seed()
    {
        using var db = new HotelDbContext();
        db.Database.EnsureCreated();
        if (db.Users.Any()) return;

        db.Users.Add(new User { FullName = "Administrateur", Email = "admin@hotel.ma",
            PasswordHash = PasswordHasher.Hash("Admin@123"), Role = UserRole.Admin });
        db.Users.Add(new User { FullName = "Réceptionniste", Email = "reception@hotel.ma",
            PasswordHash = PasswordHasher.Hash("Reception@123"), Role = UserRole.Employee });

        var simple = new RoomType { Name = "Chambre Simple", Description = "1 lit simple, Wi-Fi, TV", PricePerNight = 400, Capacity = 1 };
        var dbl = new RoomType { Name = "Chambre Double", Description = "1 lit double, climatisation, minibar", PricePerNight = 650, Capacity = 2 };
        var suite = new RoomType { Name = "Suite", Description = "Salon, chambre, vue panoramique", PricePerNight = 1200, Capacity = 4 };
        db.RoomTypes.AddRange(simple, dbl, suite);
        for (int i = 1; i <= 4; i++) db.Rooms.Add(new Room { Number = "10" + i, Floor = 1, RoomType = simple });
        for (int i = 1; i <= 4; i++) db.Rooms.Add(new Room { Number = "20" + i, Floor = 2, RoomType = dbl });
        for (int i = 1; i <= 2; i++) db.Rooms.Add(new Room { Number = "30" + i, Floor = 3, RoomType = suite });
        db.Clients.Add(new Client { FullName = "Client Démo", Email = "client@demo.ma", Phone = "0600000000", Cin = "AB123456" });
        db.SaveChanges();
        AppLogger.Info("Base de données initialisée avec les données de démonstration.");
    }
}
