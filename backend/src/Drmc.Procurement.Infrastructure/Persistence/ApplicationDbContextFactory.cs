using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Drmc.Procurement.Infrastructure.Persistence;

public class ApplicationDbContextFactory
    : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("DRMC_CONNECTION_STRING")
            ?? TryReadWebApiConnectionString()
            ?? "Server=(localdb)\\mssqllocaldb;Database=DrmcProcurement;Trusted_Connection=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    private static string? TryReadWebApiConnectionString()
    {
        var cwd = Directory.GetCurrentDirectory();
        var candidateDirs = new[]
        {
            cwd,
            Path.GetFullPath(Path.Combine(cwd, "..", "Drmc.Procurement.WebApi")),
            Path.GetFullPath(Path.Combine(cwd, "backend", "src", "Drmc.Procurement.WebApi"))
        };

        var fileNames = new[] { "appsettings.Development.json", "appsettings.json" };

        foreach (var dir in candidateDirs)
        {
            foreach (var fileName in fileNames)
            {
                var path = Path.Combine(dir, fileName);
                if (!File.Exists(path))
                    continue;

                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(path));
                    if (doc.RootElement.TryGetProperty("ConnectionStrings", out var connStrings) &&
                        connStrings.TryGetProperty("DefaultConnection", out var defaultConn))
                    {
                        var value = defaultConn.GetString();
                        if (!string.IsNullOrWhiteSpace(value))
                            return value;
                    }
                }
                catch
                {
                    // Fall through to next candidate
                }
            }
        }

        return null;
    }
}
