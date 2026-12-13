using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data.Services;

public class ReservationService
{
    /// <summary>Une chambre est libre si aucune réservation non annulée ne chevauche [ci, co[.</summary>
    public static bool IsAvailable(HotelDbContext db, int roomId, DateTime ci, DateTime co, int? excludeId = null)
    {
        var room = db.Rooms.Find(roomId);
        if (room == null || !room.IsOperational) return false;
        return !db.Reservations.Any(r => r.RoomId == roomId
            && r.Status != ReservationStatus.Cancelled
            && (excludeId == null || r.Id != excludeId)
            && ci < r.CheckOut && co > r.CheckIn);
    }

    public List<Room> FindAvailableRooms(DateTime ci, DateTime co, int? roomTypeId = null)
    {
        using var db = new HotelDbContext();
        var q = db.Rooms.Include(r => r.RoomType).Where(r => r.IsOperational);
        if (roomTypeId != null) q = q.Where(r => r.RoomTypeId == roomTypeId);
        return q.Where(r => !db.Reservations.Any(x => x.RoomId == r.Id
                    && x.Status != ReservationStatus.Cancelled && ci < x.CheckOut && co > x.CheckIn))
                .OrderBy(r => r.Number).ToList();
    }

    /// <summary>Crée une réservation. Lève ArgumentException si les dates ou la disponibilité sont invalides.</summary>
    public Reservation Create(int clientId, int roomId, DateTime ci, DateTime co,
                              ReservationStatus status = ReservationStatus.Pending)
    {
        ci = ci.Date; co = co.Date;
        if (co <= ci) throw new ArgumentException("La date de départ doit être postérieure à la date d'arrivée.");
        using var db = new HotelDbContext();
        if (!IsAvailable(db, roomId, ci, co))
            throw new ArgumentException("Cette chambre n'est pas disponible pour les dates choisies.");
        var room = db.Rooms.Include(r => r.RoomType).First(r => r.Id == roomId);
        var res = new Reservation
        {
            Reference = "RES-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            ClientId = clientId, RoomId = roomId, CheckIn = ci, CheckOut = co, Status = status,
            TotalAmount = (co - ci).Days * room.RoomType.PricePerNight
        };
        db.Reservations.Add(res);
        db.SaveChanges();
        AppLogger.Info($"Réservation créée : {res.Reference} (chambre {room.Number}, {ci:dd/MM/yyyy} -> {co:dd/MM/yyyy})");
        return res;
    }

    public void ChangeStatus(int id, ReservationStatus status)
    {
        using var db = new HotelDbContext();
        var r = db.Reservations.Find(id);
        if (r == null) return;
        r.Status = status;
        db.SaveChanges();
        AppLogger.Info($"Réservation {r.Reference} -> {status}");
    }

    public Reservation GetFull(int id)
    {
        using var db = new HotelDbContext();
        return db.Reservations.Include(r => r.Client).Include(r => r.Payments)
                 .Include(r => r.Room).ThenInclude(x => x.RoomType).FirstOrDefault(r => r.Id == id);
    }
}

public class PaymentService
{
    public void AddPayment(int reservationId, double amount, PaymentMethod method)
    {
        if (amount <= 0) throw new ArgumentException("Le montant doit être positif.");
        using var db = new HotelDbContext();
        var res = db.Reservations.Include(r => r.Payments).First(r => r.Id == reservationId);
        double paid = res.Payments.Sum(p => p.Amount);
        if (paid + amount > res.TotalAmount + 0.001)
            throw new ArgumentException($"Le paiement dépasse le reste à payer ({res.TotalAmount - paid:0.00} DH).");
        db.Payments.Add(new Payment { ReservationId = reservationId, Amount = amount, Method = method });
        if (res.Status == ReservationStatus.Pending) res.Status = ReservationStatus.Confirmed;
        db.SaveChanges();
        AppLogger.Info($"Paiement de {amount:0.00} DH enregistré pour {res.Reference}");
    }
}
