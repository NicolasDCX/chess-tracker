using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using Microsoft.EntityFrameworkCore;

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
}
