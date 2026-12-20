using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Miyar.Infrastructure.Persistence;

namespace Miyar.Infrastructure.SqlServer;

/// <summary>
/// Design-time only. The application picks its provider from configuration, but the SQL Server
/// migrations have to be generated against SQL Server itself: a migration generated for SQLite
/// cannot be replayed on SQL Server. This factory exists so `dotnet ef` can do that.
/// </summary>
public class SqlServerDesignTimeFactory : IDesignTimeDbContextFactory<MiyarDbContext>
{
    public MiyarDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<MiyarDbContext>()
            .UseSqlServer(
                "Server=localhost;Database=Miyar;User Id=sa;Password=design-time-only;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(SqlServerDesignTimeFactory).Assembly.GetName().Name))
            .Options;

        return new MiyarDbContext(options);
    }
}
