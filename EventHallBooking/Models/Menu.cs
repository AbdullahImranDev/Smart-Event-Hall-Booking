namespace EventHallBooking.Models;
public abstract class Menu(int id, int hallId, string name, decimal price, string description, bool active)
{
    public int Id { get; } = id;
    public int HallId { get; } = hallId;
    public string Name { get; } = name;
    public decimal Price { get; } = price;
    public string Description { get; } = description;
    public bool Active { get; } = active;
    public abstract string Type { get; }

    public abstract decimal CalculateCost(int guests);
    protected decimal Cost(int guests)
    {
        if (guests < 1)
            throw new ArgumentException("Guest count must be positive.");
        return Price * guests;
    }
}

public sealed class StandardMenu(int id, int hallId, string name, decimal price, string description, bool active) : Menu(id, hallId, name, price, description, active)
{
    public override string Type => "Standard";

    public override decimal CalculateCost(int guests) => Cost(guests);
}

public sealed class PremiumMenu(int id, int hallId, string name, decimal price, string description, bool active) : Menu(id, hallId, name, price, description, active)
{
    public override string Type => "Premium";

    public override decimal CalculateCost(int guests) => Cost(guests);
}

public sealed class BuffetMenu(int id, int hallId, string name, decimal price, string description, bool active) : Menu(id, hallId, name, price, description, active)
{
    public override string Type => "Buffet";

    public override decimal CalculateCost(int guests) => Cost(guests);
}
