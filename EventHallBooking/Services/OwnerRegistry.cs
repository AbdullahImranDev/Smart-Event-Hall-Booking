using EventHallBooking.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace EventHallBooking.Services;
// Single-host sidecar. No credentials or SQL schema changes. Protect file integrity
// with the same per-Windows-user key ring across releases.
public sealed class OwnerRegistry
{
    private readonly string file;
    private readonly IDataProtector protector;
    private readonly object gate = new();
    public OwnerRegistry(IConfiguration config, IDataProtectionProvider keys)
    {
        var sql = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection") ?? "");
        var db = sql.DataSource.ToLowerInvariant() + "|" + sql.InitialCatalog.ToLowerInvariant();
        var folder = config["Venuora:OwnerDirectory"]
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Venuora");
        Directory.CreateDirectory(folder);
        var tag = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(db)));
        file = Path.Combine(folder, tag + ".owners");
        protector = keys.CreateProtector("Venuora.owner-registry.v1", tag);
    }

    public T Use<T>(Func<List<OwnerEntry>, T> operation, bool save = false)
    {
        lock (gate)
        {
            using var guard = File.Open(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var rows = File.Exists(file) ? JsonSerializer.Deserialize<List<OwnerEntry>>(protector.Unprotect(File.ReadAllText(file)))! : new List<OwnerEntry>();
            var result = operation(rows);
            if (save)
                Persist(rows);
            return result;
        }
    }

    internal void Persist(List<OwnerEntry> rows)
    {
        if (!Monitor.IsEntered(gate))
            throw new InvalidOperationException();
        var temp = file + ".tmp";
        File.WriteAllText(temp, protector.Protect(JsonSerializer.Serialize(rows)));
        File.Move(temp, file, true);
    }

    public void Apply(CustomerInfo c) => Use(list =>
    {
        if (list.All(x => x.CustomerId != c.Id))
            list.Add(new(c.Id, c.Email, c.Name, "owner_" + Guid.NewGuid().ToString("N"), "Pending", new()));
        return true;
    }, true);
    public static OwnerEntry Require(List<OwnerEntry> list, int id, int? hall = null)
    {
        var entry = list.SingleOrDefault(x => x.CustomerId == id && x.State == "Approved");
        // Approval alone does not grant access to every hall.
        if (entry is null)
            throw new UnauthorizedAccessException();
        if (hall.HasValue && !entry.Halls.Contains(hall.Value))
            throw new UnauthorizedAccessException();
        return entry;
    }
}
