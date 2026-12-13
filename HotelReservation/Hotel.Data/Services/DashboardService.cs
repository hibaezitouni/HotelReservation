using Hotel.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data.Services;

public class DashboardData
{
    public int Clients { get; set; }
    public int Rooms { get; set; }
    public int ActiveReservations { get; set; }
    public double OccupancyRate { get; set; }
    public double RevenueThisMonth { get; set; }
    public List<(string Month, double Total)> RevenueByMonth { get; set; } = new();
    public List<string> Alerts { get; set; } = new();
}

public class DashboardService
{
    public DashboardData Load()
    {
        using var db = new HotelDbContext();
        var today = DateTime.Today;
        var d = new DashboardData
        {
            Clients = db.Clients.Count(),
            Rooms = db.Rooms.Count(r => r.IsOperational)
        };
        var active = db.Reservations.Where(r => r.Status != ReservationStatus.Cancelled
                                               && r.Status != ReservationStatus.Completed);
        d.ActiveReservations = active.Count();
        int occupied = db.Reservations.Count(r => r.Status != ReservationStatus.Cancelled
                                              && r.CheckIn <= today && r.CheckOut > today);
        d.OccupancyRate = d.Rooms == 0 ? 0 : Math.Round(100.0 * occupied / d.Rooms, 1);

        var payments = db.Payments.ToList();
        d.RevenueThisMonth = payments.Where(p => p.PaidAt.Year == today.Year && p.PaidAt.Month == today.Month).Sum(p => p.Amount);
        for (int i = 5; i >= 0; i--)
        {
            var m = today.AddMonths(-i);
            d.RevenueByMonth.Add(($"{m:MM/yyyy}", payments.Where(p => p.PaidAt.Year == m.Year && p.PaidAt.Month == m.Month).Sum(p => p.Amount)));
        }

        // Alertes
        int arrivals = db.Reservations.Count(r => r.CheckIn == today && r.Status != ReservationStatus.Cancelled);
        int departures = db.Reservations.Count(r => r.CheckOut == today && r.Status == ReservationStatus.CheckedIn);
        if (arrivals > 0) d.Alerts.Add($"{arrivals} arrivée(s) prévue(s) aujourd'hui.");
        if (departures > 0) d.Alerts.Add($"{departures} départ(s) prévu(s) aujourd'hui.");
        var limit = today.AddDays(2);
        var unpaid = db.Reservations.Include(r => r.Payments)
                         .Where(r => r.Status != ReservationStatus.Cancelled && r.CheckIn <= limit).ToList()
                         .Where(r => r.TotalAmount > r.Payments.Sum(p => p.Amount) + 0.001)
                         .Select(r => r.Reference).ToList();
        foreach (var refe in unpaid) d.Alerts.Add($"Paiement incomplet : {refe}");
        int pending = db.Reservations.Count(r => r.Status == ReservationStatus.Pending);
        if (pending > 0) d.Alerts.Add($"{pending} réservation(s) en attente de confirmation.");
        if (d.Alerts.Count == 0) d.Alerts.Add("Aucune alerte.");
        return d;
    }
}
