using EventHallBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace EventHallBooking.Controllers;
[Authorize(Roles = "Customer")]
public class BookingsController(PortalService portal, BookingMailer mail) : Controller
{
    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public IActionResult Index() => View(portal.Bookings(CustomerId));
    public IActionResult Details(int id)
    {
        var model = portal.BookingDetail(id, CustomerId);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public IActionResult Create(int id)
    {
        var model = portal.Details(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int id, int menuId, DateTime date, string? slot, int guests, string? eventType, Dictionary<int, int>? quantities)
    {
        try
        {
            if (!ModelState.IsValid)
                throw new ArgumentException("Check the date and numeric values.");
            int bid = portal.CreateBooking(CustomerId, id, menuId, date, slot ?? "", guests, eventType ?? "", quantities ?? new());
            TempData["Success"] = "Booking request submitted. Awaiting review by the hall owner or administrator.";
            if (!await mail.Notify(bid, "Request received"))
                TempData["Error"] = "Booking saved, but email could not be sent.";
            return RedirectToAction(nameof(Details), new { id = bid });
        }
        catch (ArgumentException e)
        {
            ViewBag.Error = e.Message;
        }
        catch (SqlException e)
        {
            ViewBag.Error = e.Number is 2601 or 2627 or 1205 ? "This slot may have just been reserved. Try another slot." : "Unable to complete booking. Check selections and try again.";
        }

        var model = portal.Details(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        if (portal.Cancel(id, CustomerId))
        {
            TempData["Success"] = "Booking cancelled.";
            if (!await mail.Notify(id, "Cancelled"))
                TempData["Error"] = "Cancellation saved, but email could not be sent.";
        }
        else
            TempData["Error"] = "Only active future bookings without payments can be cancelled here. Contact the hall manager for paid bookings.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
