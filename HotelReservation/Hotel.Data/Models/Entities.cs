namespace Hotel.Data.Models;

public enum UserRole { Admin, Employee }
public enum ReservationStatus { Pending, Confirmed, CheckedIn, Completed, Cancelled }
public enum PaymentMethod { Cash, Card, Transfer }

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Employee;
    public bool IsActive { get; set; } = true;
}

public class Client
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Cin { get; set; } = "";
    public string PasswordHash { get; set; } = "";   // vide si le client n'a pas de compte web
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<Reservation> Reservations { get; set; } = new();
}

public class RoomType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public double PricePerNight { get; set; }
    public int Capacity { get; set; } = 2;
    public string ImagePath { get; set; } = "";       // chemin ou URL de l'image
    public List<Room> Rooms { get; set; } = new();
}

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int Floor { get; set; }
    public bool IsOperational { get; set; } = true;   // false = en maintenance
    public int RoomTypeId { get; set; }
    public RoomType RoomType { get; set; }
}

public class Reservation
{
    public int Id { get; set; }
    public string Reference { get; set; } = "";
    public int ClientId { get; set; }
    public Client Client { get; set; }
    public int RoomId { get; set; }
    public Room Room { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public double TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<Payment> Payments { get; set; } = new();
    public int Nights => (CheckOut.Date - CheckIn.Date).Days;
}

public class Payment
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; }
    public double Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.Now;
}
