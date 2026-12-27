namespace EventHallBooking.Models;
public interface IBookable
{
    void CalculateCost(decimal advancePercent);
}

public sealed class Booking : IBookable
{
    private decimal balance;
    private readonly List<BookingExtra> extras;
    public Booking(Hall hall, Menu menu, int guests, IEnumerable<BookingExtra> selectedExtras)
    {
        if (guests < 1 || guests > hall.Capacity)
            throw new ArgumentException("Check the guest count against hall capacity.");
        if (menu.HallId != hall.Id)
            throw new ArgumentException("The menu belongs to another hall.");
        Hall = hall;
        Menu = menu;
        Guests = guests;
        extras = selectedExtras.ToList();
        foreach (var extra in extras)
            if (extra.Service.HallId != hall.Id || extra.Quantity < 1)
                throw new ArgumentException("Invalid extra service.");
        CalculateCost(30);
    }

    public Hall Hall { get; }
    public Menu Menu { get; }
    public int Guests { get; }
    public IReadOnlyList<BookingExtra> Extras => extras.AsReadOnly();
    public decimal HallRent => Hall.Price;
    public decimal MenuTotal => Menu.CalculateCost(Guests);

    public decimal ExtrasTotal
    {
        get
        {
            decimal total = 0;
            foreach (var extra in extras)
            {
                total += extra.Total;
            }

            return total;
        }
    }

    public decimal Total => HallRent + MenuTotal + ExtrasTotal;
    public decimal Advance { get; private set; }
    public decimal Balance => balance;

    public void CalculateCost(decimal advancePercent)
    {
        if (advancePercent < 0 || advancePercent > 100)
            throw new ArgumentException("Invalid advance percentage.");
        // Round to whole rupees. This quote does not record a payment.
        Advance = Math.Round(Total * advancePercent / 100, 0, MidpointRounding.AwayFromZero);
        balance = Total - Advance;
    }
}
