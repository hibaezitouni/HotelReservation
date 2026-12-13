using System.Security.Claims;
using Hotel.Data;
using Hotel.Data.Models;
using Hotel.Data.Services;
using Hotel.FrontOffice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.FrontOffice.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly ReservationService _res;
    private readonly EmailService _email;
    private readonly PdfService _pdf;
    public ReservationsController(ReservationService res, EmailService email, PdfService pdf)
    { _res = res; _email = email; _pdf = pdf; }

    private int ClientId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

    // Liste : recherche, filtre par statut, tri et pagination (5 par page)
    public IActionResult Index(string search, string status, string sort = "date_desc", int page = 1)
    {
        const int size = 5;
        using var db = new HotelDbContext();
        var q = db.Reservations.Include(r => r.Room).ThenInclude(x => x.RoomType)
                  .Include(r => r.Payments).Where(r => r.ClientId == ClientId);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(r => r.Reference.Contains(search) || r.Room.Number.Contains(search));
        if (Enum.TryParse<ReservationStatus>(status, out var st)) q = q.Where(r => r.Status == st);
        q = sort switch
        {
            "date_asc" => q.OrderBy(r => r.CheckIn),
            "total_asc" => q.OrderBy(r => r.TotalAmount),
            "total_desc" => q.OrderByDescending(r => r.TotalAmount),
            _ => q.OrderByDescending(r => r.CheckIn)
        };
        var (items, total) = Paging.Page(q, Math.Max(1, page), size);
        return View(new ReservationListVm
        {
            Items = items, Search = search, Status = status, Sort = sort, Total = total,
            Page = Math.Max(1, page), Pages = Paging.PageCount(total, size)
        });
    }

    [HttpGet]
    public IActionResult Create(int roomId, DateTime checkIn, DateTime checkOut)
    {
        using var db = new HotelDbContext();
        var room = db.Rooms.Include(r => r.RoomType).FirstOrDefault(r => r.Id == roomId);
        if (room == null) return NotFound();
        return View(new CreateReservationVm { Room = room, CheckIn = checkIn.Date, CheckOut = checkOut.Date });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int roomId, DateTime checkIn, DateTime checkOut, string confirm)
    {
        try
        {
            if (checkIn.Date < DateTime.Today) throw new ArgumentException("La date d'arrivée ne peut pas être dans le passé.");
            var res = _res.Create(ClientId, roomId, checkIn, checkOut, ReservationStatus.Pending);
            var full = _res.GetFull(res.Id);
            // Email de confirmation asynchrone avec le bon PDF en pièce jointe
            string body = $"<h2>Confirmation de réservation {full.Reference}</h2><p>Bonjour {full.Client.FullName},</p>" +
                          $"<p>Chambre {full.Room.Number} du {full.CheckIn:dd/MM/yyyy} au {full.CheckOut:dd/MM/yyyy}. Total : {full.TotalAmount:0.00} DH.</p>";
            await _email.SendAsync(full.Client.Email, "Confirmation de réservation " + full.Reference, body,
                                   $"Bon_{full.Reference}.pdf", _pdf.BuildVoucher(full));
            TempData["Success"] = $"Réservation {full.Reference} enregistrée. Un email de confirmation vous a été envoyé.";
            return RedirectToAction(nameof(Details), new { id = res.Id });
        }
        catch (ArgumentException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Home", new { checkIn = checkIn.ToString("yyyy-MM-dd"), checkOut = checkOut.ToString("yyyy-MM-dd") });
        }
    }

    public IActionResult Details(int id)
    {
        var r = Owned(id);
        return r == null ? NotFound() : View(r);
    }

    public IActionResult Voucher(int id)
    {
        var r = Owned(id);
        if (r == null) return NotFound();
        return File(_pdf.BuildVoucher(r), "application/pdf", $"Bon_{r.Reference}.pdf");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Cancel(int id)
    {
        var r = Owned(id);
        if (r == null) return NotFound();
        if ((r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed) && r.CheckIn > DateTime.Today)
        {
            _res.ChangeStatus(id, ReservationStatus.Cancelled);
            TempData["Success"] = "Réservation annulée.";
        }
        else TempData["Error"] = "Cette réservation ne peut plus être annulée.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Un client ne peut accéder qu'à ses propres réservations
    private Reservation Owned(int id)
    {
        var r = _res.GetFull(id);
        return r != null && r.ClientId == ClientId ? r : null;
    }
}
