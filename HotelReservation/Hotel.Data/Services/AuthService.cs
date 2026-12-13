using Hotel.Data.Models;

namespace Hotel.Data.Services;

public class AuthService
{
    /// <summary>Authentifie un employé / administrateur (back-office).</summary>
    public User LoginUser(string email, string password)
    {
        using var db = new HotelDbContext();
        var u = db.Users.FirstOrDefault(x => x.Email == email && x.IsActive);
        if (u != null && PasswordHasher.Verify(password, u.PasswordHash))
        {
            AppLogger.Info($"Connexion back-office : {email}");
            return u;
        }
        AppLogger.Warn($"Échec de connexion back-office : {email}");
        return null;
    }

    /// <summary>Authentifie un client (front-office).</summary>
    public Client LoginClient(string email, string password)
    {
        using var db = new HotelDbContext();
        var c = db.Clients.FirstOrDefault(x => x.Email == email);
        if (c != null && PasswordHasher.Verify(password, c.PasswordHash))
        {
            AppLogger.Info($"Connexion client : {email}");
            return c;
        }
        AppLogger.Warn($"Échec de connexion client : {email}");
        return null;
    }

    /// <summary>Création de compte client. Retourne null si l'email existe déjà.</summary>
    public Client RegisterClient(string fullName, string email, string phone, string password)
    {
        using var db = new HotelDbContext();
        if (db.Clients.Any(c => c.Email == email))
        {
            var existing = db.Clients.First(c => c.Email == email);
            if (!string.IsNullOrEmpty(existing.PasswordHash)) return null;
            existing.PasswordHash = PasswordHasher.Hash(password);   // client créé par l'hôtel : activation du compte
            db.SaveChanges();
            return existing;
        }
        var client = new Client { FullName = fullName, Email = email, Phone = phone,
                                  PasswordHash = PasswordHasher.Hash(password) };
        db.Clients.Add(client);
        db.SaveChanges();
        AppLogger.Info($"Nouveau compte client : {email}");
        return client;
    }
}
