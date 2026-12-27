using Microsoft.AspNetCore.DataProtection;
using EventHallBooking.Data;
using EventHallBooking.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var protection = builder.Services.AddDataProtection().SetApplicationName("Venuora.OwnerPortal.v1");
// MonsterASP hosts the app in wwwroot and provides a private sibling directory.
if (builder.Environment.IsProduction() &&
    string.Equals(new DirectoryInfo(builder.Environment.ContentRootPath).Name, "wwwroot", StringComparison.OrdinalIgnoreCase))
{
    var storage = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "private", "Venuora"));
    builder.Configuration["Venuora:OwnerDirectory"] = Path.Combine(storage, "owners");
    var keys = Directory.CreateDirectory(Path.Combine(storage, "keys"));
    protection.PersistKeysToFileSystem(keys);
}
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<PortalService>();
builder.Services.AddSingleton<OwnerRegistry>();
builder.Services.AddScoped<BookingMailer>();
builder.Services.AddSingleton<IOtpEmailSender, OtpEmailSender>();
builder.Services.AddSingleton<OtpChallengeService>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true }));
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});
builder.Services.AddAuthorization();
var app = builder.Build();
if (app.Environment.IsDevelopment() && builder.Configuration["VenuoraSetup"] == "true")
{
    DemoSetup.Run(app.Services.GetRequiredService<IDbConnectionFactory>());
}

if (app.Environment.IsDevelopment() && (builder.Configuration["OpenVenuora"] == "true" || builder.Configuration["VenuoraSetup"] == "true"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        if (OperatingSystem.IsWindows())
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("http://localhost:5195/Halls") { UseShellExecute = true });
            }
            catch
            {
                Console.WriteLine("Open http://localhost:5195/Halls");
            }
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
