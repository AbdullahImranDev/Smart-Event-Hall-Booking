using EventHallBooking.Models;
using EventHallBooking.Services;
using EventHallBooking.Controllers;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;

var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = "Server=offline;Database=check" + Guid.NewGuid().ToString("N") }).Build();
var keys = new EphemeralDataProtectionProvider();
var registry = new OwnerRegistry(config, keys);
var portal = new PortalService(null !); // Any access to SQL in a denied path will fail this check.
registry.Apply(new(1, "First", "a@example.com", "1234567890"));
registry.Apply(new(2, "Second", "b@example.com", "1234567890"));
registry.Use(rows =>
{
    rows[0] = rows[0] with
    {
        State = "Approved",
        Halls = new()
        {
            101
        }
    };
    rows[1] = rows[1] with
    {
        State = "Approved",
        Halls = new()
        {
            202
        }
    };
    return true;
}, true);
var reloaded = new OwnerRegistry(config, keys);
if (reloaded.Use(rows => OwnerRegistry.Require(rows, 1, 101)).Halls.Contains(202))
    throw new Exception();
var owner = new OwnerController(reloaded, portal, null !, null !);
owner.ControllerContext = new ControllerContext
{
    HttpContext = new DefaultHttpContext
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, "Owner") }, "test"))
    }
};
if (owner.Remove(202)is not ForbidResult || await owner.Review(202, 30, "Approved", null)is not ForbidResult)
    throw new Exception();
registry.Use(rows =>
{
    rows[0] = rows[0] with
    {
        State = "Suspended"
    };
    return true;
}, true);
if (owner.Remove(101)is not ForbidResult || await owner.Review(101, 1, "Approved", null)is not ForbidResult)
    throw new Exception();
Console.WriteLine("PASS: protected mapping round trip, cross-owner removal and review blocked, suspended access blocked.");
var venue = new Hall(1, "Test", "Lahore", "Test", 150, 62500, "", "", true);
var food = new StandardMenu(1, 1, "Standard", 1250, "", true);
var quote = new Booking(venue, food, 100, []);
if (quote.Total != 187500 || quote.Advance != 56250 || quote.Balance != 131250)
    throw new Exception("Pricing");
var plus = new Booking(venue, food, 150, [new(new ExtraService(1, 1, "Lights", 2000, true), 2)]);
if (plus.Total != 254000)
    throw new Exception("Extras");
static void MustReject(Action attempt)
{
    try
    {
        attempt();
    }
    catch (ArgumentException)
    {
        return;
    }

    throw new Exception("Invalid booking accepted");
}

MustReject(() => new Booking(venue, food, 151, []));
MustReject(() => new Booking(venue, food, 0, []));
MustReject(() => new Booking(venue, new StandardMenu(2, 2, "Other", 1, "", true), 1, []));
MustReject(() => new Booking(venue, food, 1, [new(new ExtraService(2, 2, "Other", 1, true), 1)]));
Console.WriteLine("PASS: rent, menu, advance, balance, extras, capacity and hall matching.");
