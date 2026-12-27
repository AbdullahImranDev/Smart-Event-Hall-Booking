namespace EventHallBooking.Models;
public sealed class HallOwner(int id, string name) : User(id, name)
{
    public override string Role => "Owner";
}

public record OwnerEntry(int CustomerId, string Email, string Name, string Key, string State, List<int> Halls);
public record OwnerBoard(OwnerEntry Account, List<Hall> Halls, List<BookingSummary> Bookings);
