using Hotel.Data.Models;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Data.Services;

public static class QrService
{
    public static byte[] GeneratePng(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(10);
    }
}

public class PdfService
{
    /// <summary>Bon de réservation PDF avec QR Code (référence + client + dates).</summary>
    public byte[] BuildVoucher(Reservation r)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        string qrText = $"{r.Reference}|{r.Client.FullName}|{r.Room.Number}|{r.CheckIn:yyyy-MM-dd}|{r.CheckOut:yyyy-MM-dd}";
        byte[] qr = QrService.GeneratePng(qrText);
        double paid = r.Payments?.Sum(p => p.Amount) ?? 0;

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(t => t.FontSize(11));

                page.Header().Column(c =>
                {
                    c.Item().Text("HÔTEL — BON DE RÉSERVATION").FontSize(20).Bold().FontColor(Colors.Green.Darken3);
                    c.Item().Text($"Référence : {r.Reference}").FontSize(13).SemiBold();
                    c.Item().PaddingVertical(6).LineHorizontal(1).LineColor(Colors.Green.Medium);
                });

                page.Content().Column(c =>
                {
                    c.Spacing(6);
                    c.Item().Text("Client").Bold();
                    c.Item().Text($"{r.Client.FullName}  —  {r.Client.Email}  —  {r.Client.Phone}");
                    c.Item().PaddingTop(8).Text("Séjour").Bold();
                    c.Item().Text($"Chambre {r.Room.Number} ({r.Room.RoomType.Name}) — étage {r.Room.Floor}");
                    c.Item().Text($"Arrivée : {r.CheckIn:dd/MM/yyyy}    Départ : {r.CheckOut:dd/MM/yyyy}    ({r.Nights} nuit(s))");
                    c.Item().Text($"Statut : {r.Status}");
                    c.Item().PaddingTop(8).Text("Montants").Bold();
                    c.Item().Text($"Total : {r.TotalAmount:0.00} DH    Payé : {paid:0.00} DH    Reste : {r.TotalAmount - paid:0.00} DH");
                    c.Item().PaddingTop(16).AlignCenter().Width(130).Image(qr);
                    c.Item().AlignCenter().Text("Présentez ce QR Code à la réception").FontSize(9).Italic();
                });

                page.Footer().AlignCenter().Text($"Édité le {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8);
            });
        }).GeneratePdf();
    }
}
