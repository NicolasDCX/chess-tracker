using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ChessTracker.Infrastructure.Persistence;

/// <summary>
/// Contexte EF Core. Il joue aussi le rôle d'unité de travail : les repositories
/// ajoutent/modifient des entités, le service appelle <see cref="IUnitOfWork.SaveChangesAsync"/> une seule fois.
/// </summary>
public sealed class ChessTrackerDbContext(DbContextOptions<ChessTrackerDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Player> Players => Set<Player>();

    public DbSet<Game> Games => Set<Game>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ChessTrackerDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Toutes les dates sont stockées en UTC. SQL Server (datetime2) ne conserve pas cette information :
        // on la rétablit à la lecture pour que l'API renvoie des dates ISO 8601 suffixées par « Z ».
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
