using EventHallBooking.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EventHallBooking.Services;
public partial class PortalService
{
    public Dictionary<int, string> HallNames()
    {
        using var c = Open();
        return Read(c, "SELECT hall_id,hall_name,city FROM dbo.HALL", r => (Id: ReadInt(r, "hall_id"), Title: ReadText(r, "hall_name") + " · " + ReadText(r, "city"))).ToDictionary(x => x.Id, x => x.Title);
    }

    // Reviewer records have no usable password. Only the admin username may sign in as Admin.
    public void EnsureReviewer(OwnerEntry o)
    {
        using var c = Open();
        Execute(c, "IF NOT EXISTS (SELECT 1 FROM dbo.ADMIN WHERE username=@k) INSERT dbo.ADMIN(username,password_hash) VALUES(@k,'DISABLED-REVIEW-ONLY')", null, ("@k", o.Key));
    }

    private static int Reviewer(SqlConnection c, OwnerEntry o, SqlTransaction? tx = null)
    {
        using var cmd = Command(c, "SELECT a.admin_id FROM dbo.ADMIN a CROSS JOIN dbo.CUSTOMER u WHERE a.username=@k AND u.customer_id=@id AND u.email=@e", tx, ("@k", o.Key), ("@id", o.CustomerId), ("@e", o.Email));
        return cmd.ExecuteScalar()is int n ? n : throw new UnauthorizedAccessException();
    }

    public OwnerBoard Board(OwnerEntry o)
    {
        using var c = Open();
        Reviewer(c, o);
        var halls = new List<Hall>();
        var bookings = new List<BookingSummary>();
        foreach (var id in o.Halls)
        {
            halls.AddRange(Read(c, "SELECT * FROM dbo.HALL WHERE hall_id=@h", MapHall, null, ("@h", id)));
            bookings.AddRange(Read(c, "SELECT v.* FROM dbo.vw_BookingSummary v JOIN dbo.BOOKING b ON b.booking_id=v.booking_id WHERE b.hall_id=@h", r => MapBooking(r)with { SourceHall = id }, null, ("@h", id)));
        }

        return new(o, halls, bookings.OrderByDescending(x => x.Id).ToList());
    }

    public void AddOwned(OwnerRegistry registry, int uid, string name, string city, string address, int capacity, decimal rent, string menu, decimal rate, string? description, string? image)
    {
        if (new[]
        {
            name,
            city,
            address,
            menu
        }.Any(string.IsNullOrWhiteSpace) || name.Length > 120 || city.Length > 60 || address.Length > 250 || menu.Length > 100 || capacity < 1 || rent < 0 || rent > 9999999999.99m || rate <= 0 || rate > 99999999.99m || (description?.Length ?? 0) > 1000)
            throw new ArgumentException("Check the hall details and menu price.");
        using var c = Open();
        // Hold registry lock through SQL commit. A failed registry write rolls SQL back.
        registry.Use(list =>
        {
            var o = OwnerRegistry.Require(list, uid);
            using var t = c.BeginTransaction();
            Reviewer(c, o, t);
            using var cmd = Command(c, "INSERT dbo.HALL(hall_name,city,address,capacity,base_price,description,image_path,is_active) OUTPUT INSERTED.hall_id VALUES(@n,@city,@a,@cap,@p,@d,@img,1)", t, ("@n", name.Trim()), ("@city", city.Trim()), ("@a", address.Trim()), ("@cap", capacity), ("@p", rent), ("@d", description), ("@img", image));
            int id = (int)cmd.ExecuteScalar()!;
            Execute(c, "INSERT dbo.MENU(hall_id,menu_name,menu_type,price_per_person,is_active) VALUES(@h,@n,'Standard',@r,1)", t, ("@h", id), ("@n", menu.Trim()), ("@r", rate));
            o.Halls.Add(id);
            registry.Persist(list);
            t.Commit();
            return id;
        });
    }

    public void HideOwned(OwnerEntry o, int hall)
    {
        if (!o.Halls.Contains(hall))
            throw new UnauthorizedAccessException();
        using var c = Open();
        Reviewer(c, o);
        Execute(c, "UPDATE dbo.HALL SET is_active=0 WHERE hall_id=@h", null, ("@h", hall));
    }

    public bool Decide(OwnerEntry o, int hall, int booking, string status, string? remarks)
    {
        if (!o.Halls.Contains(hall))
            throw new UnauthorizedAccessException();
        if (status is not ("Approved" or "Rejected") || (remarks?.Length ?? 0) > 500)
            throw new ArgumentException("Invalid decision.");
        using var c = Open();
        int reviewer = Reviewer(c, o);
        return Execute(c, "UPDATE dbo.BOOKING SET status=@s, admin_id=@a, admin_remarks=@r WHERE booking_id=@id AND hall_id=@h AND status='Pending'", null, ("@s", status), ("@a", reviewer), ("@r", remarks), ("@id", booking), ("@h", hall)) == 1;
    }
}
