using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace iMPrints.Infrastructure.Data;

// Used only by Add-Migration / Update-Database so they know which LocalDB to target.
public class PlatformDbContextFactory : IDesignTimeDbContextFactory<PlatformDbContext>
{
    public PlatformDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=iMPrints_Platform2;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;
        return new PlatformDbContext(options);
    }
}

public class TenantDbContextFactory : IDesignTimeDbContextFactory<TenantDbContext>
{
    public TenantDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=iMPrints_TenantA2;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;
        return new TenantDbContext(options);
    }
}
