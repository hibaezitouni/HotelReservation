using Hotel.Data;
using Hotel.Data.Services;
using Hotel.FrontOffice.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.FrontOffice.Controllers;

public class HomeController : Controller
{
    private readonly ReservationService _res;
    public HomeController(ReservationService res) { _res = res; }

    public IActionResult Index(DateTime? checkIn, DateTime? checkOut, int? typeId)
    {
        var vm = new SearchVm { TypeId = typeId };
        using (var db = new HotelDbContext()) vm.Types = db.RoomTypes.OrderBy(t => t.PricePerNight).ToList();
        if (checkIn != null && checkOut != null)
        {
            vm.CheckIn = checkIn.Value.Date; vm.CheckOut = checkOut.Value.Date; vm.Searched = true;
            if (vm.CheckIn < DateTime.Today) vm.Error = "La date d'arrivée ne peut pas être dans le passé.";
            else if (vm.CheckOut <= vm.CheckIn) vm.Error = "La date de départ doit être postérieure à l'arrivée.";
            else vm.Rooms = _res.FindAvailableRooms(vm.CheckIn, vm.CheckOut, typeId);
        }
        return View(vm);
    }

    public IActionResult Error() => Content("Une erreur est survenue. Veuillez réessayer.");
}
