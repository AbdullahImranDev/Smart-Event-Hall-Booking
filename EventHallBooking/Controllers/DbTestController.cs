using EventHallBooking.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text;

namespace EventHallBooking.Controllers;

public class DbTestController : Controller
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly IWebHostEnvironment _environment;

    public DbTestController(
        IDbConnectionFactory connectionFactory,
        IWebHostEnvironment environment)
    {
        _connectionFactory = connectionFactory;
        _environment = environment;
    }

    public async Task<IActionResult> Index()
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        string[] tables =
        {
            "CUSTOMER", "ADMIN", "HALL", "MENU",
            "EXTRA_SERVICE", "BOOKING",
            "BOOKING_EXTRA", "PAYMENT"
        };

        var report = new StringBuilder();

        try
        {
            await using var connection =
                _connectionFactory.CreateConnection();

            await connection.OpenAsync();

            report.AppendLine("CONNECTION: SUCCESS");
            report.AppendLine($"Database: {connection.Database}");
            report.AppendLine();

            foreach (var table in tables)
            {
                await using var command = new SqlCommand(
                    $"SELECT COUNT(*) FROM dbo.{table}",
                    connection);

                var count = await command.ExecuteScalarAsync();

                report.AppendLine($"{table}: {count} rows");
            }

            return Content(report.ToString(), "text/plain");
        }
        catch (Exception ex)
        {
            return Content(
                $"CONNECTION FAILED: {ex.Message}",
                "text/plain");
        }
    }
}