using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace VhsPerfekt.Infrastructure.Datenbank;

/// <summary>Nur für "dotnet ef ..." zur Entwicklungszeit (lokaler Container, deploy/docker-compose.yml).</summary>
internal sealed class DesignZeitFabrik : IDesignTimeDbContextFactory<VhsPerfektDbContext>
{
    public VhsPerfektDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<VhsPerfektDbContext>().UseNpgsql(Registrierung.Entwicklungsverbindung, s => s.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)).Options);
}
