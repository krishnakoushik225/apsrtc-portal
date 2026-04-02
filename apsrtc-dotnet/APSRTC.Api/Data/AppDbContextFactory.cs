using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace APSRTC.Api.Data;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // Prefer env var set by user:
        // export Database__ConnectionString="Host=...;Port=...;Database=...;Username=...;Password=..."
        var connectionString =
            Environment.GetEnvironmentVariable("Database__ConnectionString")
            ?? Environment.GetEnvironmentVariable("DATABASE__CONNECTIONSTRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback to Spring-style vars if provided
            var dbUrl = Environment.GetEnvironmentVariable("DB_URL");
            var dbUser = Environment.GetEnvironmentVariable("DB_USERNAME");
            var dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");

            if (!string.IsNullOrWhiteSpace(dbUrl))
            {
                var csb = new Npgsql.NpgsqlConnectionStringBuilder(dbUrl);
                if (!string.IsNullOrWhiteSpace(dbUser)) csb.Username = dbUser;
                if (!string.IsNullOrWhiteSpace(dbPassword)) csb.Password = dbPassword;
                connectionString = csb.ConnectionString;
            }
        }

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Missing DB connection for design-time. Set Database__ConnectionString (recommended).");

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}

