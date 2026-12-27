namespace EventHallBooking.Models;
public record ExtraService(int Id, int HallId, string Name, decimal Price, bool Active);
public record BookingExtra(ExtraService Service, int Quantity)
{
    public decimal Total => Service.Price * Quantity;
}
