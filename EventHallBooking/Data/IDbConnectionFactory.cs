using Microsoft.Data.SqlClient;

namespace EventHallBooking.Data;

public interface IDbConnectionFactory
{
    SqlConnection CreateConnection();
}