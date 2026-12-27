using EventHallBooking.Data;
using EventHallBooking.Helpers;
using EventHallBooking.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EventHallBooking.Services;
public partial class PortalService
{
    public User? Login(string login, string password, bool admin, out string? registeredEmail)
    {
        registeredEmail = null;
        using var c = Open();
        var rows = admin ? Read(c, "SELECT admin_id AS id, username AS name, password_hash, '' AS email FROM dbo.ADMIN WHERE username=@login AND username='admin'", r => (Id: ReadInt(r, "id"), Name: ReadText(r, "name"), Hash: ReadText(r, "password_hash"), Email: ReadText(r, "email")), null, ("@login", login)) : Read(c, "SELECT customer_id AS id, full_name AS name, password_hash, email FROM dbo.CUSTOMER WHERE email=@login", r => (Id: ReadInt(r, "id"), Name: ReadText(r, "name"), Hash: ReadText(r, "password_hash"), Email: ReadText(r, "email")), null, ("@login", login));
        if (rows.Count == 0 || !PasswordHasher.Verify(password, rows[0].Hash))
            return null;
        var u = rows[0];
        if (!admin)
            registeredEmail = u.Email;
        return admin ? new Admin(u.Id, u.Name) : new Customer(u.Id, u.Name);
    }

    public string? RegisteredCustomerEmail(string email)
    {
        using var c = Open();
        using var cmd = Command(c, "SELECT email FROM dbo.CUSTOMER WHERE email=@email", null, ("@email", email));
        return cmd.ExecuteScalar() as string;
    }

    public bool ResetCustomerPassword(string verifiedEmail, string password)
    {
        using var c = Open();
        using var cmd = Command(c, "UPDATE dbo.CUSTOMER SET password_hash=@hash WHERE email=@email", null, ("@hash", PasswordHasher.Hash(password)), ("@email", verifiedEmail));
        return cmd.ExecuteNonQuery() == 1;
    }

    public PendingRegistration PrepareRegistration(string name, string email, string phone, string password)
    {
        name = name.Trim();
        email = email.Trim().ToLowerInvariant();
        phone = phone.Trim();
        if (name.Length < 2 || name.Length > 100 || email.Length > 150 || phone.Length < 10 || phone.Length > 20 || phone.Any(ch => !char.IsAsciiDigit(ch) && ch != '+' && ch != ' ' && ch != '-') || password.Length < 8 || password.Length > 128 || !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new ArgumentException("Enter a valid name, email, phone and password (8–128 characters).");
        using var c = Open();
        using var cmd = Command(c, "SELECT COUNT(*) FROM dbo.CUSTOMER WHERE email=@e", null, ("@e", email));
        if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
            throw new ArgumentException("This email cannot be registered. Try signing in.");
        return new PendingRegistration(name, email, phone, PasswordHasher.Hash(password));
    }

    public int CompleteRegistration(PendingRegistration registration)
    {
        using var c = Open();
        using var insert = Command(c, "INSERT dbo.CUSTOMER(full_name,email,phone,password_hash) OUTPUT INSERTED.customer_id VALUES(@n,@e,@p,@h)", null, ("@n", registration.Name), ("@e", registration.Email), ("@p", registration.Phone), ("@h", registration.PasswordHash));
        return (int)insert.ExecuteScalar()!;
    }

    public void SaveCustomer(int id, string name, string phone)
    {
        if (id < 1 || name.Trim().Length < 2 || name.Length > 100 || phone.Length < 10 || phone.Length > 20 || phone.Any(ch => !char.IsAsciiDigit(ch) && ch != '+' && ch != ' ' && ch != '-'))
            throw new ArgumentException("Check customer name and phone.");
        using var c = Open();
        Execute(c, "UPDATE dbo.CUSTOMER SET full_name=@n,phone=@p WHERE customer_id=@id", null, ("@n", name.Trim()), ("@p", phone.Trim()), ("@id", id));
    }

    public CustomerInfo Profile(int id)
    {
        using var c = Open();
        return Read(c, "SELECT customer_id,full_name,email,phone FROM dbo.CUSTOMER WHERE customer_id=@id", r => new CustomerInfo(id, ReadText(r, "full_name"), ReadText(r, "email"), ReadText(r, "phone")), null, ("@id", id)).Single();
    }

    public bool ChangePassword(int id, string current, string next)
    {
        using var c = Open();
        using var cmd = Command(c, "SELECT password_hash FROM dbo.CUSTOMER WHERE customer_id=@id", null, ("@id", id));
        if (cmd.ExecuteScalar()is not string hash || !PasswordHasher.Verify(current, hash))
            return false;
        return Execute(c, "UPDATE dbo.CUSTOMER SET password_hash=@new WHERE customer_id=@id AND password_hash=@old", null, ("@new", PasswordHasher.Hash(next)), ("@id", id), ("@old", hash)) == 1;
    }
}
