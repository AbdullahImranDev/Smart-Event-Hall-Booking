using EventHallBooking.Data;
using EventHallBooking.Helpers;
using EventHallBooking.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EventHallBooking.Services;
public partial class PortalService
{
    public static bool ValidSlot(string slot) => slot is "Morning" or "Afternoon" or "Evening";
    // Filter by rent only. Food and extras are priced at booking time.
    public List<Hall> Search(string location = "", int guests = 0, decimal? budget = null, DateTime? date = null, string slot = "")
    {
        using var c = Open();
        return Read(c, """
            SELECT h.* FROM dbo.HALL h
            WHERE h.is_active=1 AND h.capacity>=@guests
              AND (@location=N'' OR CHARINDEX(@location,CONCAT(h.hall_name,N' ',h.address,N' ',h.city) COLLATE Latin1_General_100_CI_AI)>0)
              AND (@budget IS NULL OR h.base_price<=@budget)
              AND (@date IS NULL OR (SELECT COUNT(DISTINCT b.time_slot) FROM dbo.BOOKING b WHERE b.hall_id=h.hall_id AND b.event_date=@date AND (@slot='' OR b.time_slot=@slot) AND b.status IN ('Pending','Approved')) < CASE WHEN @slot='' THEN 3 ELSE 1 END)
            ORDER BY h.hall_name
            """, MapHall, null, ("@guests", Math.Max(0, guests)), ("@location", location.Trim()), ("@budget", budget), ("@date", date?.Date), ("@slot", slot));
    }

    public HallDetails? Details(int id)
    {
        using var c = Open();
        var h = Read(c, "SELECT * FROM dbo.HALL WHERE hall_id=@id AND is_active=1", MapHall, null, ("@id", id)).FirstOrDefault();
        return h is null ? null : new(h, Read(c, "SELECT * FROM dbo.MENU WHERE hall_id=@id AND is_active=1 ORDER BY price_per_person", MapMenu, null, ("@id", id)), Read(c, "SELECT * FROM dbo.EXTRA_SERVICE WHERE hall_id=@id AND is_active=1 ORDER BY item_name", MapExtra, null, ("@id", id)));
    }

    public void SaveHall(int id, string name, string city, string address, int capacity, decimal price, string? description, bool active, string? imagePath = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 || string.IsNullOrWhiteSpace(city) || city.Length > 60 || string.IsNullOrWhiteSpace(address) || address.Length > 250 || capacity < 1 || price < 0 || price > 9999999999.99m || (description?.Length ?? 0) > 1000)
            throw new ArgumentException("Check hall fields.");
        using var c = Open();
        Execute(c, id == 0 ? "INSERT dbo.HALL(hall_name,city,address,capacity,base_price,description,is_active,image_path) VALUES(@n,@city,@a,@cap,@p,@d,@active,@image)" : "UPDATE dbo.HALL SET hall_name=@n,city=@city,address=@a,capacity=@cap,base_price=@p,description=@d,is_active=@active,image_path=COALESCE(@image,image_path) WHERE hall_id=@id", null, ("@id", id), ("@n", name), ("@city", city), ("@a", address), ("@cap", capacity), ("@p", price), ("@d", description), ("@active", active), ("@image", imagePath));
    }

    public void SaveMenu(int id, int hallId, string name, string type, decimal price, string? description, bool active)
    {
        if (hallId < 1 || string.IsNullOrWhiteSpace(name) || name.Length > 100 || type is not ("Standard" or "Premium" or "Buffet") || price <= 0 || price > 99999999.99m || (description?.Length ?? 0) > 500)
            throw new ArgumentException("Check menu fields.");
        using var c = Open();
        Execute(c, id == 0 ? "INSERT dbo.MENU(hall_id,menu_name,menu_type,price_per_person,description,is_active) VALUES(@h,@n,@t,@p,@d,@a)" : "UPDATE dbo.MENU SET menu_name=@n,menu_type=@t,price_per_person=@p,description=@d,is_active=@a WHERE menu_id=@id AND hall_id=@h", null, ("@id", id), ("@h", hallId), ("@n", name), ("@t", type), ("@p", price), ("@d", description), ("@a", active));
    }

    public void SaveExtra(int id, int hallId, string name, decimal price, bool active)
    {
        if (hallId < 1 || string.IsNullOrWhiteSpace(name) || name.Length > 100 || price < 0 || price > 99999999.99m)
            throw new ArgumentException("Check extra service fields.");
        using var c = Open();
        Execute(c, id == 0 ? "INSERT dbo.EXTRA_SERVICE(hall_id,item_name,price,is_active) VALUES(@h,@n,@p,@a)" : "UPDATE dbo.EXTRA_SERVICE SET item_name=@n,price=@p,is_active=@a WHERE extra_id=@id AND hall_id=@h", null, ("@id", id), ("@h", hallId), ("@n", name), ("@p", price), ("@a", active));
    }
}
