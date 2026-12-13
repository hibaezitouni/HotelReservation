using System.Security.Cryptography;
using System.Text;

namespace Hotel.Data.Services;

/// <summary>Hachage PBKDF2 des mots de passe (jamais de mot de passe en clair).</summary>
public static class PasswordHasher
{
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
    }

    public static bool Verify(string password, string stored)
    {
        if (string.IsNullOrEmpty(stored) || !stored.Contains('.')) return false;
        var parts = stored.Split('.');
        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] expected = Convert.FromBase64String(parts[1]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}

/// <summary>Journalisation dans un fichier par jour : Logs/hotel-AAAA-MM-JJ.log</summary>
public static class AppLogger
{
    private static readonly object Lock = new();

    private static void Write(string level, string message)
    {
        try
        {
            string dir = Path.Combine(DbConfig.Folder, "Logs");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, $"hotel-{DateTime.Now:yyyy-MM-dd}.log");
            lock (Lock)
                File.AppendAllText(file, $"{DateTime.Now:HH:mm:ss} [{level}] {message}{Environment.NewLine}", Encoding.UTF8);
        }
        catch { /* le journal ne doit jamais faire planter l'application */ }
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message, Exception ex = null) => Write("ERROR", ex == null ? message : message + " : " + ex);
}

public static class Paging
{
    public static (List<T> Items, int Total) Page<T>(IQueryable<T> query, int page, int size)
    {
        int total = query.Count();
        var items = query.Skip((page - 1) * size).Take(size).ToList();
        return (items, total);
    }
    public static int PageCount(int total, int size) => Math.Max(1, (int)Math.Ceiling(total / (double)size));
}
