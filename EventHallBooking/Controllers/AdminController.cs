using EventHallBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace EventHallBooking.Controllers;
[Authorize(Roles = "Admin")]
public class AdminController(PortalService portal, IWebHostEnvironment environment, BookingMailer mail, OwnerRegistry owners) : Controller
{
    public IActionResult Owners()
    {
        ViewData["HallNames"] = portal.HallNames();
        return View(owners.Use(rows => rows.ToList()));
    }

    [HttpPost]
    public IActionResult Access(int id, string state)
    {
        if (state is not ("Approved" or "Rejected" or "Suspended"))
            return BadRequest();
        bool changed = owners.Use(rows =>
        {
            var i = rows.FindIndex(o => o.CustomerId == id);
            if (i < 0)
                return false;
            if (state == "Approved")
                portal.EnsureReviewer(rows[i]);
            rows[i] = rows[i] with
            {
                State = state
            };
            return true;
        }, true);
        if (!changed)
            return NotFound();
        TempData["Success"] = "Owner access updated.";
        return RedirectToAction(nameof(Owners));
    }

    public IActionResult Index(string? section)
    {
        ViewBag.Section = section is "overview" or "bookings" or "halls" or "menus" or "extras" or "customers" ? section : "overview";
        if (ViewBag.Section == "overview")
            ViewData["Trends"] = portal.Trends();
        return View(portal.Dashboard());
    }

    public IActionResult Details(int id)
    {
        var model = portal.BookingDetail(id, null);
        return model is null ? NotFound() : View(model);
    }

    private IActionResult Save(Action action, string section)
    {
        try
        {
            if (!ModelState.IsValid)
                throw new ArgumentException("Check the input fields.");
            action();
            TempData["Success"] = "Changes saved.";
        }
        catch (ArgumentException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (SqlException)
        {
            TempData["Error"] = "Database rejected the change. Check duplicate names and required fields.";
        }

        return RedirectToAction(nameof(Index), new { section });
    }

    [HttpPost]
    public async Task<IActionResult> Review(int id, string status, string? remarks, decimal percent = 30)
    {
        try
        {
            if (!ModelState.IsValid || !portal.Review(id, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), status, remarks, percent))
                throw new ArgumentException("Only pending bookings can be reviewed.");
            TempData["Success"] = "Booking reviewed.";
            if (!await mail.Notify(id, status))
                TempData["Error"] = "Review saved, but email could not be sent.";
        }
        catch (ArgumentException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (SqlException)
        {
            TempData["Error"] = "Review could not be saved.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Pay(int id, decimal amount, string type, string? notes)
    {
        try
        {
            if (!ModelState.IsValid)
                throw new ArgumentException("Check amount.");
            portal.Pay(id, amount, type, notes);
            TempData["Success"] = "Payment recorded.";
            if (!await mail.Notify(id, "Payment recorded"))
                TempData["Error"] = "Payment saved, but email could not be sent.";
        }
        catch (ArgumentException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (SqlException)
        {
            TempData["Error"] = "Payment could not be saved.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public IActionResult Hall(int id, string name, string city, string address, int capacity, decimal price, string? description, bool active = false, IFormFile? image = null) => Save(() =>
    {
        string? imagePath = null;
        string? filePath = null;
        if (image is { Length: > 0 })
        {
            if (image.Length > 3 * 1024 * 1024)
                throw new ArgumentException("Images must be 3 MB or smaller.");
            using var file = image.OpenReadStream();
            byte[] signature = new byte[8];
            int read = file.Read(signature, 0, signature.Length);
            string extension;
            if (read >= 3 && signature[0] == 255 && signature[1] == 216 && signature[2] == 255)
                extension = ".jpg";
            else if (read == 8 && signature.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                extension = ".png";
            else
                throw new ArgumentException("Only JPEG and PNG images are accepted.");
            string folder = Path.Combine(environment.WebRootPath, "uploads");
            Directory.CreateDirectory(folder);
            string filename = Guid.NewGuid().ToString("N") + extension;
            filePath = Path.Combine(folder, filename);
            imagePath = "/uploads/" + filename;
            using var destination = System.IO.File.Create(filePath);
            image.CopyTo(destination);
        }

        try
        {
            portal.SaveHall(id, name ?? "", city ?? "", address ?? "", capacity, price, description, active, imagePath);
        }
        catch
        {
            if (filePath is not null && System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
            throw;
        }
    }, "halls");
    [HttpPost]
    public IActionResult Customer(int id, string name, string phone) => Save(() => portal.SaveCustomer(id, name ?? "", phone ?? ""), "customers");
    [HttpPost]
    public IActionResult Menu(int id, int hallId, string name, string type, decimal price, string? description, bool active = false) => Save(() => portal.SaveMenu(id, hallId, name ?? "", type ?? "", price, description, active), "menus");
    [HttpPost]
    public IActionResult Extra(int id, int hallId, string name, decimal price, bool active = false) => Save(() => portal.SaveExtra(id, hallId, name ?? "", price, active), "extras");
}
