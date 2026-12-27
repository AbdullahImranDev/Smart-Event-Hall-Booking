using Microsoft.Data.SqlClient;

namespace EventHallBooking.Data;
internal static class DemoSetup
{
    internal static void Run(IDbConnectionFactory factory)
    {
        using var db = factory.CreateConnection();
        db.Open();
        if (!string.Equals(db.Database, "EventHallBookingDB", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the existing EventHallBookingDB database.");
        var path = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "Database", "04_Expand.sql"));
        using var command = new SqlCommand(File.ReadAllText(path), db)
        {
            CommandTimeout = 60
        };
        using var r = command.ExecuteReader();
        if (r.Read())
            Console.WriteLine($"Active venues: {r["active_after"]}. Added: {r["halls_added"]}. New menus: {r["menus_added"]}. New services: {r["services_added"]}.");
    }
}
