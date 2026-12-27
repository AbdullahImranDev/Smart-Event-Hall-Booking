using EventHallBooking.Models;
using EventHallBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHallBooking.Controllers;
public class HallsController(PortalService portal) : Controller
{
    public IActionResult Index(string? location, int? guests = null, decimal? budget = null, DateTime? date = null, string? slot = null)
    {
        location = (location ?? "").Trim();
        slot = (slot ?? "").Trim();
        var count = guests ?? 0;
        string? error = null;
        if (!ModelState.IsValid || count < 0 || budget < 0 || location.Length > 250)
            error = "Check the date, location, guest count and budget. Use numbers without commas.";
        else if (date.HasValue && date.Value.Date < DateTime.Today)
            error = "Choose today or a future event date.";
        else if (slot.Length > 0 && !PortalService.ValidSlot(slot))
            error = "Choose Morning, Afternoon or Evening.";
        else if (slot.Length > 0 && !date.HasValue)
            error = "Choose an event date to check this time slot.";
        ViewData["FilterError"] = error;
        var results = error is null ? portal.Search(location, count, budget, date, slot) : new List<Hall>();
        if (error is null && budget.HasValue && results.Count == 0)
        {
            var cheapest = portal.Search(location, count, null, date, slot).OrderBy(h => h.Price).FirstOrDefault();
            if (cheapest != null)
                ViewData["Closest"] = $"{cheapest.Name} has the lowest rent for these filters at Rs. {cheapest.Price:N0}.";
        }

        return View(new HallSearch(results, location, count, budget, date, slot));
    }

    public IActionResult Details(int id)
    {
        var model = portal.Details(id);
        return model is null ? NotFound() : View(model);
    }
}
