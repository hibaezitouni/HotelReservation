using System.Net;
using System.Net.Mail;
using System.Text.Json;

namespace Hotel.Data.Services;

/// <summary>Paramètres SMTP lus dans %LOCALAPPDATA%/HotelReservation/email.json</summary>
public class EmailSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "reservation@hotel.ma";
    public bool EnableSsl { get; set; } = true;

    public static EmailSettings Load()
    {
        string path = Path.Combine(DbConfig.Folder, "email.json");
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(DbConfig.Folder);
            File.WriteAllText(path, JsonSerializer.Serialize(new EmailSettings(), new JsonSerializerOptions { WriteIndented = true }));
            return new EmailSettings();
        }
        return JsonSerializer.Deserialize<EmailSettings>(File.ReadAllText(path)) ?? new EmailSettings();
    }
}

public class EmailService
{
    /// <summary>Envoi asynchrone. Sans serveur SMTP configuré, le message est seulement journalisé.</summary>
    public async Task SendAsync(string to, string subject, string htmlBody, string attachmentName = null, byte[] attachment = null)
    {
        var s = EmailSettings.Load();
        if (string.IsNullOrWhiteSpace(s.Host))
        {
            AppLogger.Info($"[EMAIL simulé - SMTP non configuré] À : {to} | Objet : {subject}");
            return;
        }
        try
        {
            using var msg = new MailMessage(s.From, to, subject, htmlBody) { IsBodyHtml = true };
            if (attachment != null)
                msg.Attachments.Add(new Attachment(new MemoryStream(attachment), attachmentName ?? "document.pdf", "application/pdf"));
            using var smtp = new SmtpClient(s.Host, s.Port)
            {
                EnableSsl = s.EnableSsl,
                Credentials = new NetworkCredential(s.User, s.Password)
            };
            await smtp.SendMailAsync(msg);
            AppLogger.Info($"Email envoyé à {to} : {subject}");
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Échec d'envoi d'email à {to}", ex);
        }
    }
}
