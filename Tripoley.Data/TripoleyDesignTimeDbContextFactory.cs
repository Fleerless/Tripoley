using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tripoley.Data;

public sealed class TripoleyDesignTimeDbContextFactory : IDesignTimeDbContextFactory<TripoleyDbContext>
{
    public TripoleyDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TripoleyDbContext>()
            .UseNpgsql("Host=localhost;Database=tripoley;Username=tripoley;Password=tripoley")
            .Options;

        return new TripoleyDbContext(options);
    }
}
