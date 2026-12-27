using EventHallBooking.Models;
using EventHallBooking.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using System.Net.Mail;
using System.Security.Claims;

namespace EventHallBooking.Controllers;
[EnableRateLimiting("auth")]
public class AccountController(PortalService portal, OwnerRegistry owners, IConfiguration config, OtpChallengeService otp, ILogger<AccountController> logger) : Controller
{
    private string ClientAddress => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "local";

    [HttpGet]
    public IActionResult Login() => View();
    [HttpPost]
    public async Task<IActionResult> Login(string? login, string? password, bool admin = false, bool owner = false, string? returnUrl = null)
    {
        string loginPage = owner ? "~/Views/Owner/Login.cshtml" : "Login";
        if (owner)
            ViewData["OwnerLogin"] = true;
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password) || password.Length > 128 || login.Length > 150)
        {
            ViewBag.Error = "Enter your login and password.";
            return View(loginPage);
        }

        // Verify credentials before sending a one-time code.
        var account = portal.Login(login.Trim(), password, admin, out var registeredEmail);
        if (account is null)
        {
            ViewBag.Error = "Invalid credentials.";
            return View(loginPage);
        }

        if (admin)
        {
            registeredEmail = config["Venuora:AdminEmail"] ?? config["Smtp:From"] ?? config["Smtp:Username"];
            returnUrl = null;
        }
        else if (owner)
        {
            account = new HallOwner(account.Id, account.Name);
            returnUrl = null;
        }

        try
        {
            string email = registeredEmail ?? throw new InvalidOperationException("Registered email is missing.");
            string token = await otp.StartAsync(email, "login", ClientAddress, user: account, returnUrl: returnUrl);
            return View("Verify", new OtpVerificationPage(token, email, "login"));
        }
        catch (ArgumentException e)
        {
            ViewBag.Error = e.Message;
        }
        catch (SmtpException e)
        {
            logger.LogWarning("SMTP sign-in delivery failed: {Status}", e.StatusCode);
            ViewBag.Error = "Email could not be sent. Check SMTP setup and try again.";
        }
        catch (InvalidOperationException)
        {
            ViewBag.Error = "Email service is unavailable. Ask the administrator to check SMTP settings.";
        }
        catch (FormatException)
        {
            ViewBag.Error = "Email delivery settings are invalid.";
        }

        return View(loginPage);
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View();
    [HttpPost]
    public async Task<IActionResult> ForgotPassword(string? email)
    {
        email = email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 150 || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
        {
            ViewBag.Error = "Enter a valid email address.";
            return View();
        }

        // Give the browser the same page even for an unknown address.
        string token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        try
        {
            var recipient = portal.RegisteredCustomerEmail(email);
            if (recipient != null)
                token = await otp.StartAsync(recipient, "reset", ClientAddress);
        }
        catch (Exception ex)when (ex is SmtpException or ArgumentException or InvalidOperationException or FormatException or SqlException)
        {
            logger.LogWarning("Password recovery unavailable ({Reason})", ex.GetType().Name);
        }

        return View("ResetPassword", model: token);
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(string? token, string? code, string? password, string? confirm)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password.Length > 128 || password != confirm)
        {
            ViewBag.Error = "Enter matching passwords of 8–128 characters.";
            return View(model: token ?? "");
        }

        var result = otp.Verify(token ?? "", code?.Trim() ?? "", reset: true);
        if (!result.Success)
        {
            ViewBag.Error = "Incorrect or expired code. After five failed attempts, request a new code.";
            return View(model: token ?? "");
        }

        try
        {
            if (portal.ResetCustomerPassword(result.Email, password))
            {
                await HttpContext.SignOutAsync();
                TempData["Success"] = "Password updated. Sign in with your new password.";
                return RedirectToAction(nameof(Login));
            }
        }
        catch (SqlException ex)
        {
            logger.LogWarning("Reset database error {Number}", ex.Number);
        }

        TempData["Error"] = "Password could not be updated. Request a fresh code.";
        return RedirectToAction(nameof(ForgotPassword));
    }

    [HttpGet]
    public IActionResult Register() => View();
    [HttpPost]
    public async Task<IActionResult> Register(string? name, string? email, string? phone, string? password, bool owner = false)
    {
        try
        {
            ViewData["OwnerSignup"] = owner;
            var pending = portal.PrepareRegistration(name ?? "", email ?? "", phone ?? "", password ?? "");
            string token = await otp.StartAsync(pending.Email, "signup", ClientAddress, registration: pending with { Owner = owner });
            return View("Verify", new OtpVerificationPage(token, pending.Email, "signup"));
        }
        catch (ArgumentException e)
        {
            ViewBag.Error = e.Message;
        }
        catch (SqlException)
        {
            ViewBag.Error = "Cannot register with these details. Try signing in or contact the administrator.";
        }
        catch (SmtpException e)
        {
            logger.LogWarning("SMTP registration delivery failed: {Status}", e.StatusCode);
            ViewBag.Error = "Email could not be sent. Check SMTP setup and try again.";
        }
        catch (InvalidOperationException)
        {
            ViewBag.Error = "Email service is unavailable. Ask the administrator to check SMTP settings.";
        }
        catch (FormatException)
        {
            ViewBag.Error = "Email delivery settings are invalid.";
        }

        return View(ViewData["OwnerSignup"] is true ? "~/Views/Owner/Register.cshtml" : "Register");
    }

    [HttpPost]
    public async Task<IActionResult> Verify(string? token, string? code)
    {
        var result = otp.Verify(token ?? "", code?.Trim() ?? "");
        if (!result.Success)
            return View(new OtpVerificationPage(token ?? "", result.Email, result.Purpose, result.Message));
        if (result.Registration is not null)
        {
            try
            {
                int id = portal.CompleteRegistration(result.Registration);
                if (result.Registration.Owner)
                {
                    owners.Apply(portal.Profile(id));
                    TempData["Success"] = "Email verified. Your owner application is awaiting admin approval.";
                    return RedirectToAction("Login", "Owner");
                }

                TempData["Success"] = "Email verified. Your account is ready. Please sign in.";
                return RedirectToAction(nameof(Login));
            }
            catch (SqlException)
            {
                TempData["Error"] = "Account could not be created. The email may already be registered.";
                return RedirectToAction(nameof(Register));
            }
        }

        if (result.User is HallOwner applicant)
            owners.Apply(portal.Profile(applicant.Id));
        if (result.User is not null)
            return await IssueCookie(result.User, result.ReturnUrl);
        return RedirectToAction(nameof(Login));
    }

    private async Task<IActionResult> IssueCookie(User u, string? returnUrl)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new Claim(ClaimTypes.Name, u.Name),
            new Claim(ClaimTypes.Role, u.Role)
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction("Index", u.Role == "Admin" ? "Admin" : u.Role == "Owner" ? "Owner" : "Bookings");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Denied() => View();
}
