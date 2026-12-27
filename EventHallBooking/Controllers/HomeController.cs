using System.Diagnostics;
using EventHallBooking.Models;
using EventHallBooking.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHallBooking.Controllers;
public class HomeController(PortalService portal) : Controller
{
    public IActionResult Index() => View(portal.Search().Take(6).ToList());
    public IActionResult Privacy() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
