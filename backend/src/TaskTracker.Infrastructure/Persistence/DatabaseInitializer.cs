using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace TaskTracker.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Runs at startup. SQL Server: apply EF migrations. SQLite: create the schema directly
    /// (the migrations are SQL Server specific). Then optionally seed demo data.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (db.Database.IsSqlite())
            await db.Database.EnsureCreatedAsync();
        else if (configuration.GetValue("Database:ApplyMigrationsOnStartup", false))
            await db.Database.MigrateAsync();

        if (configuration.GetValue("Database:SeedDemoData", false))
            await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
    }
}
