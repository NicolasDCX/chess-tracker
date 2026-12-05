using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChessTracker.Infrastructure.Persistence.Repositories;

internal sealed class PlayerRepository(ChessTrackerDbContext db) : IPlayerRepository
{
    public Task<Player?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        db.Players.FirstOrDefaultAsync(p => p.Username == username, ct);

    public async Task<IReadOnlyList<PlayerSummaryDto>> GetSummariesAsync(CancellationToken ct = default) =>
        await ToSummaries(db.Players.OrderBy(p => p.DisplayName)).ToListAsync(ct);

    public Task<PlayerSummaryDto?> GetSummaryAsync(string username, CancellationToken ct = default) =>
        ToSummaries(db.Players.Where(p => p.Username == username)).FirstOrDefaultAsync(ct);

    public void Add(Player player) => db.Players.Add(player);

    public void Remove(Player player) => db.Players.Remove(player);

    // Projection directe en SQL : seules les colonnes utiles sont lues, le COUNT et le MAX
    // sont calculés par SQL Server (sous-requêtes corrélées) au lieu de charger les parties.
    private static IQueryable<PlayerSummaryDto> ToSummaries(IQueryable<Player> players) =>
        players.AsNoTracking().Select(p => new PlayerSummaryDto(
            p.Username,
            p.DisplayName,
            p.Games.Count(),
            p.Games.Max(g => (DateTime?)g.PlayedAt),
            p.LastImportedAt));
}
