namespace EventHallBooking.Models;
public abstract class User
{
    protected User(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public int Id { get; }
    public string Name { get; }
    public abstract string Role { get; }
}

public sealed class Customer(int id, string name) : User(id, name)
{
    public override string Role => "Customer";
}

public sealed class Admin(int id, string name) : User(id, name)
{
    public override string Role => "Admin";
}
