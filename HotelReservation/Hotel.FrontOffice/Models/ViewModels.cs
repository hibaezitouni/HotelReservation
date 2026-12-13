using System.ComponentModel.DataAnnotations;
using Hotel.Data.Models;

namespace Hotel.FrontOffice.Models;

public class SearchVm
{
    public DateTime CheckIn { get; set; } = DateTime.Today.AddDays(1);
    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(2);
    public int? TypeId { get; set; }
    public bool Searched { get; set; }
    public string Error { get; set; }
    public List<RoomType> Types { get; set; } = new();
    public List<Room> Rooms { get; set; } = new();
    public int Nights => Math.Max(1, (CheckOut.Date - CheckIn.Date).Days);
}

public class RegisterVm
{
    [Required(ErrorMessage = "Le nom est obligatoire"), Display(Name = "Nom complet")]
    public string FullName { get; set; }
    [Required, EmailAddress(ErrorMessage = "Email invalide")]
    public string Email { get; set; }
    [Display(Name = "Téléphone")]
    public string Phone { get; set; }
    [Required, MinLength(6, ErrorMessage = "6 caractères minimum"), DataType(DataType.Password), Display(Name = "Mot de passe")]
    public string Password { get; set; }
    [Compare("Password", ErrorMessage = "Les mots de passe ne correspondent pas"), DataType(DataType.Password), Display(Name = "Confirmation")]
    public string ConfirmPassword { get; set; }
}

public class LoginVm
{
    [Required, EmailAddress] public string Email { get; set; }
    [Required, DataType(DataType.Password), Display(Name = "Mot de passe")] public string Password { get; set; }
    public string ReturnUrl { get; set; }
}

public class CreateReservationVm
{
    public Room Room { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public int Nights => (CheckOut.Date - CheckIn.Date).Days;
    public double Total => Nights * (Room?.RoomType?.PricePerNight ?? 0);
}

public class ReservationListVm
{
    public List<Reservation> Items { get; set; } = new();
    public string Search { get; set; }
    public string Status { get; set; }
    public string Sort { get; set; }
    public int Page { get; set; } = 1;
    public int Pages { get; set; } = 1;
    public int Total { get; set; }
}
