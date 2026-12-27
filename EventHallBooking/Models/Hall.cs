namespace EventHallBooking.Models;
public sealed class Hall
{
    private int capacity;
    public Hall(int id, string name, string city, string address, int capacity, decimal price, string description, string imagePath, bool active)
    {
        Id = id;
        Name = name;
        City = city;
        Address = address;
        Capacity = capacity;
        Price = price;
        Description = description;
        ImagePath = DemoPhotos.Resolve(name, city, imagePath);
        Active = active;
    }

    public int Id { get; }
    public string Name { get; }
    public string City { get; }
    public string Address { get; }

    public int Capacity
    {
        get => capacity;
        private set
        {
            if (value <= 0)
                throw new ArgumentException("Capacity must be positive.");
            capacity = value;
        }
    }

    public decimal Price { get; }
    public string Description { get; }
    public string ImagePath { get; }
    public bool Active { get; }
}
