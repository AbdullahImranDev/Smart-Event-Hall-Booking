using EventHallBooking.Data;
using EventHallBooking.Helpers;
using EventHallBooking.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EventHallBooking.Services;
public partial class PortalService
{
    public AdminData Dashboard()
    {
        using var c = Open();
        return new(Read(c, "SELECT * FROM dbo.HALL ORDER BY hall_name", MapHall), Read(c, "SELECT * FROM dbo.MENU ORDER BY hall_id,menu_name", MapMenu), Read(c, "SELECT * FROM dbo.EXTRA_SERVICE ORDER BY hall_id,item_name", MapExtra), Read(c, "SELECT * FROM dbo.vw_BookingSummary ORDER BY created_at DESC", MapBooking), Read(c, "SELECT * FROM dbo.CUSTOMER ORDER BY full_name", r => new CustomerInfo(ReadInt(r, "customer_id"), ReadText(r, "full_name"), ReadText(r, "email"), ReadText(r, "phone"))));
    }

    public bool Review(int id, int adminId, string status, string? remarks, decimal percent)
    {
        if (status is not ("Approved" or "Rejected") || percent < 0 || percent > 100 || (remarks?.Length ?? 0) > 500)
            throw new ArgumentException("Invalid review.");
        using var c = Open();
        return Execute(c, "UPDATE dbo.BOOKING SET status=@s,admin_id=@a,admin_remarks=@r,advance_percent=@p WHERE booking_id=@id AND status='Pending'", null, ("@s", status), ("@a", adminId), ("@r", remarks), ("@p", percent), ("@id", id)) > 0;
    }

    public void Pay(int id, decimal amount, string type, string? notes)
    {
        if (amount <= 0 || amount > 9999999999.99m || type is not ("Advance" or "Partial" or "Final") || (notes?.Length ?? 0) > 250)
            throw new ArgumentException("Invalid payment.");
        using var c = Open();
        using var t = c.BeginTransaction(IsolationLevel.Serializable);
        using var check = Command(c, "SELECT total_cost-COALESCE((SELECT SUM(amount) FROM dbo.PAYMENT WHERE booking_id=@id),0) FROM dbo.BOOKING WITH(UPDLOCK,HOLDLOCK) WHERE booking_id=@id AND status='Approved'", t, ("@id", id));
        var due = check.ExecuteScalar();
        if (due is null || due is DBNull || amount > Convert.ToDecimal(due))
            throw new ArgumentException("Booking must be approved and payment cannot exceed outstanding amount.");
        Execute(c, "INSERT dbo.PAYMENT(booking_id,amount,pay_type,notes) VALUES(@id,@amount,@type,@notes)", t, ("@id", id), ("@amount", amount), ("@type", type), ("@notes", notes));
        t.Commit();
    }

    public List<MonthlyStats> Trends()
    {
        using var c = Open();
        return Read(c, """
            SELECT d.start_date,
                (SELECT COUNT(*) FROM dbo.BOOKING WHERE created_at>=d.start_date AND created_at<DATEADD(month,1,d.start_date)) requests,
                (SELECT COALESCE(SUM(amount),0) FROM dbo.PAYMENT WHERE paid_on>=d.start_date AND paid_on<DATEADD(month,1,d.start_date)) received
            FROM (VALUES(-5),(-4),(-3),(-2),(-1),(0)) n(offset_month)
            CROSS APPLY (SELECT DATEADD(month,n.offset_month,DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1)) start_date) d
            ORDER BY d.start_date
            """, r => new MonthlyStats(r.GetDateTime(0), r.GetInt32(1), r.GetDecimal(2)));
    }
}
