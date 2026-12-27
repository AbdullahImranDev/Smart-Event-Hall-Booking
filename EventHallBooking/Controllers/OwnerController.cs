using EventHallBooking.Services;
using EventHallBooking.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace EventHallBooking.Controllers;
[Authorize(Roles = "Owner")]
public class OwnerController(OwnerRegistry registry, PortalService portal, BookingMailer mail, IWebHostEnvironment env) : Controller
{
    private int Id => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [AllowAnonymous, HttpGet]
    public IActionResult Login() => View();
    [AllowAnonymous, HttpGet]
    public IActionResult Register() => View();
    public IActionResult Index()
    {
        try
        {
            return registry.Use<IActionResult>(rows =>
            {
                var entry = rows.SingleOrDefault(r => r.CustomerId == Id);
                if (entry == null)
                    return Forbid();
                if (entry.State != "Approved")
                    return View("Status", entry);
                return View(portal.Board(entry));
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    private IActionResult Back(string message, bool error = false)
    {
        TempData[error ? "Error" : "Success"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Add(string name, string city, string address, int capacity, decimal rent, string menu, decimal rate, string? description, IFormFile? image)
    {
        if (!ModelState.IsValid)
            return Back("Complete all required fields.", true);
        try
        {
            registry.Use(rows => OwnerRegistry.Require(rows, Id));
            string? photo = null;
            if (image is { Length: > 0 })
            {
                if (image.Length > 3145728)
                    return Back("Photo must be under 3 MB.", true);
                using var file = image.OpenReadStream();
                byte[] header = new byte[8];
                if (file.Read(header, 0, 8) != 8)
                    return Back("Invalid photo.", true);
                string ext = header.Take(3).SequenceEqual(new byte[] { 255, 216, 255 }) ? ".jpg" : header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ? ".png" : "";
                if (ext == "")
                    return Back("Use a JPEG or PNG.", true);
                file.Position = 0;
                var folder = Path.Combine(env.WebRootPath, "uploads");
                Directory.CreateDirectory(folder);
                var filename = Guid.NewGuid().ToString("N") + ext;
                using var output = System.IO.File.Create(Path.Combine(folder, filename));
                file.CopyTo(output);
                photo = "/uploads/" + filename;
            }

            portal.AddOwned(registry, Id, name, city, address, capacity, rent, menu, rate, description, photo);
            return Back("Hall published with its first menu.");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException e)
        {
            return Back(e.Message, true);
        }
        catch (SqlException)
        {
            return Back("Hall could not be added. Check the name, city and prices.", true);
        }
    }

    [HttpPost]
    public IActionResult Remove(int hall)
    {
        try
        {
            registry.Use(rows =>
            {
                portal.HideOwned(OwnerRegistry.Require(rows, Id, hall), hall);
                return true;
            });
            return Back("Listing hidden. Existing bookings remain available.");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Review(int hall, int booking, string status, string? remarks)
    {
        try
        {
            if (!registry.Use(rows => portal.Decide(OwnerRegistry.Require(rows, Id, hall), hall, booking, status, remarks)))
                return NotFound();
            var sent = await mail.Notify(booking, status);
            return Back(sent ? "Booking updated." : "Decision saved. Email delivery failed.", !sent);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException e)
        {
            return Back(e.Message, true);
        }
    }
}
