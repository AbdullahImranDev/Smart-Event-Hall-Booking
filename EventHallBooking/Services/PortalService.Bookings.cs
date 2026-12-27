using EventHallBooking.Data;
using EventHallBooking.Helpers;
using EventHallBooking.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EventHallBooking.Services;
public partial class PortalService
{
    public int CreateBooking(int customerId, int hallId, int menuId, DateTime date, string slot, int guests, string eventType, Dictionary<int, int> quantities)
    {
        if (date.Date < DateTime.Today || !ValidSlot(slot))
            throw new ArgumentException("Choose a valid date and time slot.");

        if (eventType.Trim().Length < 2 || eventType.Length > 50)
            throw new ArgumentException("Enter an event type with 2 to 50 characters.");

        if (guests < 1)
            throw new ArgumentException("At least one guest is required.");

        foreach (int amount in quantities.Values)
        {
            if (amount < 0 || amount > 1000)
                throw new ArgumentException("Extra quantities must be between 0 and 1000.");
        }

        // Keep the availability check and both inserts in one transaction.
        using var c = Open();
        using var t = c.BeginTransaction(IsolationLevel.Serializable);
        var hall = Read(c, "SELECT * FROM dbo.HALL WHERE hall_id=@id AND is_active=1", MapHall, t, ("@id", hallId)).SingleOrDefault() ?? throw new ArgumentException("Hall unavailable.");
        var menu = Read(c, "SELECT * FROM dbo.MENU WHERE menu_id=@m AND hall_id=@id AND is_active=1", MapMenu, t, ("@m", menuId), ("@id", hallId)).SingleOrDefault() ?? throw new ArgumentException("Menu unavailable.");
        var available = Read(c, "SELECT * FROM dbo.EXTRA_SERVICE WHERE hall_id=@id AND is_active=1", MapExtra, t, ("@id", hallId));
        var extras = new List<BookingExtra>();
        foreach (var (id, quantity) in quantities)
        {
            if (quantity == 0)
                continue;
            var extra = available.SingleOrDefault(x => x.Id == id) ?? throw new ArgumentException("Invalid extra.");
            extras.Add(new BookingExtra(extra, quantity));
        }

        var booking = new Booking(hall, menu, guests, extras);
        // Pending and approved bookings both reserve a slot.
        using (var check = Command(c, "SELECT COUNT(*) FROM dbo.BOOKING WITH(UPDLOCK,HOLDLOCK) WHERE hall_id=@id AND event_date=@date AND time_slot=@slot AND status IN ('Pending','Approved')", t, ("@id", hallId), ("@date", date.Date), ("@slot", slot)))
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                throw new ArgumentException("This time slot is already reserved.");
        using var cmd = Command(c, """
           INSERT dbo.BOOKING(customer_id,hall_id,menu_id,event_type,event_date,time_slot,guest_count,hall_rent,menu_total,extras_total,advance_percent)
           OUTPUT INSERTED.booking_id VALUES(@c,@h,@m,@event,@date,@slot,@guests,@rent,@menu,@extras,30)
           """, t, ("@c", customerId), ("@h", hallId), ("@m", menuId), ("@event", eventType.Trim()), ("@date", date.Date), ("@slot", slot), ("@guests", guests), ("@rent", booking.HallRent), ("@menu", booking.MenuTotal), ("@extras", booking.ExtrasTotal));
        int bookingId = Convert.ToInt32(cmd.ExecuteScalar());
        foreach (var e in booking.Extras)
            Execute(c, "INSERT dbo.BOOKING_EXTRA(booking_id,extra_id,quantity,unit_price) VALUES(@b,@e,@q,@p)", t, ("@b", bookingId), ("@e", e.Service.Id), ("@q", e.Quantity), ("@p", e.Service.Price));
        t.Commit();
        return bookingId;
    }

    public List<BookingSummary> Bookings(int? customerId = null)
    {
        using var c = Open();
        return Read(c, "SELECT v.* FROM dbo.vw_BookingSummary v JOIN dbo.BOOKING b ON b.booking_id=v.booking_id WHERE (@id IS NULL OR b.customer_id=@id) ORDER BY v.created_at DESC", MapBooking, null, ("@id", customerId));
    }

    public BookingDetails? BookingDetail(int id, int? customerId)
    {
        using var c = Open();
        var b = Read(c, "SELECT v.* FROM dbo.vw_BookingSummary v JOIN dbo.BOOKING b ON b.booking_id=v.booking_id WHERE v.booking_id=@id AND (@c IS NULL OR b.customer_id=@c)", MapBooking, null, ("@id", id), ("@c", customerId)).SingleOrDefault();
        return b is null ? null : new(b, Read(c, "SELECT * FROM dbo.PAYMENT WHERE booking_id=@id ORDER BY paid_on DESC", r => new Payment(ReadInt(r, "payment_id"), ReadDecimal(r, "amount"), ReadText(r, "pay_type"), Convert.ToDateTime(r["paid_on"]), ReadText(r, "notes")), null, ("@id", id)), Read(c, "SELECT e.item_name,x.quantity,x.unit_price FROM dbo.BOOKING_EXTRA x JOIN dbo.EXTRA_SERVICE e ON e.extra_id=x.extra_id WHERE x.booking_id=@id", r => new BookingExtraRecord(ReadText(r, "item_name"), ReadInt(r, "quantity"), ReadDecimal(r, "unit_price")), null, ("@id", id)));
    }

    public bool Cancel(int id, int customerId)
    {
        using var c = Open();
        return Execute(c, "UPDATE dbo.BOOKING SET status='Cancelled' WHERE booking_id=@id AND customer_id=@c AND status IN ('Pending','Approved') AND event_date>=CONVERT(date,GETDATE()) AND NOT EXISTS(SELECT 1 FROM dbo.PAYMENT WHERE booking_id=@id)", null, ("@id", id), ("@c", customerId)) > 0;
    }

    public string BookingEmail(int id)
    {
        using var c = Open();
        using var cmd = Command(c, "SELECT c.email FROM dbo.CUSTOMER c JOIN dbo.BOOKING b ON b.customer_id=c.customer_id WHERE b.booking_id=@id", null, ("@id", id));
        return (string)cmd.ExecuteScalar()!;
    }
}
