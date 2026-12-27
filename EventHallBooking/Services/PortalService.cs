using EventHallBooking.Data;
using EventHallBooking.Helpers;
using EventHallBooking.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EventHallBooking.Services;
public partial class PortalService(IDbConnectionFactory factory)
{
    private SqlConnection Open()
    {
        var c = factory.CreateConnection();
        try
        {
            c.Open();
            using var cmd = new SqlCommand("SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET QUOTED_IDENTIFIER ON; SET NUMERIC_ROUNDABORT OFF;", c);
            cmd.ExecuteNonQuery();
            return c;
        }
        catch
        {
            c.Dispose();
            throw;
        }
    }

    private static SqlCommand Command(SqlConnection c, string sql, SqlTransaction? t, params (string, object? )[] args)
    {
        var cmd = new SqlCommand(sql, c, t);
        foreach (var(name, value)in args)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    private static List<T> Read<T>(SqlConnection c, string sql, Func<SqlDataReader, T> map, SqlTransaction? t = null, params (string, object? )[] args)
    {
        using var cmd = Command(c, sql, t, args);
        using var r = cmd.ExecuteReader();
        var result = new List<T>();
        while (r.Read())
            result.Add(map(r));
        return result;
    }

    private static int Execute(SqlConnection c, string sql, SqlTransaction? t = null, params (string, object? )[] args)
    {
        using var cmd = Command(c, sql, t, args);
        return cmd.ExecuteNonQuery();
    }

    private static string ReadText(SqlDataReader r, string col) => Convert.ToString(r[col]) ?? "";
    private static int ReadInt(SqlDataReader r, string col) => Convert.ToInt32(r[col]);
    private static decimal ReadDecimal(SqlDataReader r, string col) => Convert.ToDecimal(r[col]);
    private static bool ReadBool(SqlDataReader r, string col) => Convert.ToBoolean(r[col]);
    private static Hall MapHall(SqlDataReader r) => new(ReadInt(r, "hall_id"), ReadText(r, "hall_name"), ReadText(r, "city"), ReadText(r, "address"), ReadInt(r, "capacity"), ReadDecimal(r, "base_price"), ReadText(r, "description"), ReadText(r, "image_path"), ReadBool(r, "is_active"));
    private static Menu MapMenu(SqlDataReader r)
    {
        int id = ReadInt(r, "menu_id"), h = ReadInt(r, "hall_id");
        string n = ReadText(r, "menu_name"), desc = ReadText(r, "description");
        decimal p = ReadDecimal(r, "price_per_person");
        bool a = ReadBool(r, "is_active");
        return ReadText(r, "menu_type") switch
        {
            "Premium" => new PremiumMenu(id, h, n, p, desc, a),
            "Buffet" => new BuffetMenu(id, h, n, p, desc, a),
            _ => new StandardMenu(id, h, n, p, desc, a)};
    }

    private static ExtraService MapExtra(SqlDataReader r) => new(ReadInt(r, "extra_id"), ReadInt(r, "hall_id"), ReadText(r, "item_name"), ReadDecimal(r, "price"), ReadBool(r, "is_active"));
    private static BookingSummary MapBooking(SqlDataReader r) => new(ReadInt(r, "booking_id"), ReadText(r, "customer_name"), ReadText(r, "hall_name"), ReadText(r, "city"), ReadText(r, "menu_name"), ReadText(r, "event_type"), Convert.ToDateTime(r["event_date"]), ReadText(r, "time_slot"), ReadInt(r, "guest_count"), ReadDecimal(r, "hall_rent"), ReadDecimal(r, "menu_total"), ReadDecimal(r, "extras_total"), ReadDecimal(r, "total_cost"), ReadDecimal(r, "advance_percent"), ReadDecimal(r, "advance_amount"), ReadDecimal(r, "balance_amount"), ReadDecimal(r, "paid_amount"), ReadDecimal(r, "outstanding_amount"), ReadText(r, "status"), ReadText(r, "admin_remarks"));
}
