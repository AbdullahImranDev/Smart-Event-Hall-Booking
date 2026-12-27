using EventHallBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace EventHallBooking.Controllers;
[Authorize(Roles = "Customer")]
public class ProfileController(PortalService portal) : Controller
{
    private int Id => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public IActionResult Index() => View(portal.Profile(Id));
    public IActionResult Wishlist() => View(portal.Search());
    [HttpPost]
    public async Task<IActionResult> Update(string? name, string? phone)
    {
        try
        {
            portal.SaveCustomer(Id, name ?? "", phone ?? "");
            var identity = (ClaimsIdentity)User.Identity!;
            if (identity.FindFirst(ClaimTypes.Name)is Claim old)
                identity.RemoveClaim(old);
            identity.AddClaim(new Claim(ClaimTypes.Name, name!.Trim()));
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
            TempData["Success"] = "Profile updated.";
        }
        catch (ArgumentException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (SqlException)
        {
            TempData["Error"] = "Could not save the profile.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Password(string? current, string? next, string? confirm)
    {
        if (string.IsNullOrEmpty(current) || current.Length > 128 || string.IsNullOrWhiteSpace(next) || next.Length is < 8 or > 128 || next != confirm || current == next)
            TempData["Error"] = "Enter your current password and a different, matching new password (8–128 characters).";
        else if (portal.ChangePassword(Id, current, next))
        {
            await HttpContext.SignOutAsync();
            TempData["Success"] = "Password changed. Sign in again.";
            return RedirectToAction("Login", "Account");
        }
        else
            TempData["Error"] = "Check your current password.";
        return RedirectToAction(nameof(Index));
    }
}
