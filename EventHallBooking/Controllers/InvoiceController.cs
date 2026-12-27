using EventHallBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EventHallBooking.Controllers;
[Authorize(Roles = "Customer,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class InvoiceController(PortalService portal) : Controller
{
    public IActionResult Index(int id)
    {
        int? customer = User.IsInRole("Admin") ? null : int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var details = portal.BookingDetail(id, customer);
        if (details is null || details.Booking.Status != "Approved")
            return NotFound();
        return View(details);
    }
}
