using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KaomojiSite.Data;

// Same tables as AppDbContext, but with its OWN migration history
public class SqlServerAppDbContext : AppDbContext
{
    public SqlServerAppDbContext(DbContextOptions<SqlServerAppDbContext> options)
        : base(options) { }
}

// Used only by the "dotnet ef" tool when generating migrations.
// The connection string is a dummy: generating a migration never connects to a database.
public class SqlServerAppDbContextFactory : IDesignTimeDbContextFactory<SqlServerAppDbContext>
{
    public SqlServerAppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SqlServerAppDbContext>()
            .UseSqlServer("Server=localhost;Database=KaomojiDesignTime;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new SqlServerAppDbContext(options);
    }
}