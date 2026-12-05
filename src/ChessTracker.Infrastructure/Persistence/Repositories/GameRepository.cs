using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ChessTracker.Infrastructure.Persistence.Repositories;

internal sealed class GameRepository(ChessTrackerDbContext db) : IGameRepository
{
    public Task<GameDateRange?> GetDateRangeAsync(int playerId, CancellationToken ct = default) =>
        PlayerGames(playerId)
            .GroupBy(g => g.PlayerId)
            .Select(group => new GameDateRange(group.Min(g => g.PlayedAt), group.Max(g => g.PlayedAt)))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlySet<string>> GetExistingLichessIdsAsync(
        int playerId, IReadOnlyCollection<string> lichessIds, CancellationToken ct = default)
    {
        if (lichessIds.Count == 0)
        {
            return new HashSet<string>();
        }

        var existing = await PlayerGames(playerId)
            .Where(g => lichessIds.Contains(g.LichessId))
            .Select(g => g.LichessId)
            .ToListAsync(ct);

        return existing.ToHashSet(StringComparer.Ordinal);
    }

    public void AddRange(IEnumerable<Game> games) => db.Games.AddRange(games);

    public Task<int> CountAsync(int playerId, CancellationToken ct = default) =>
        PlayerGames(playerId).CountAsync(ct);

    public async Task<PagedResult<Game>> SearchAsync(int playerId, GameQuery query, CancellationToken ct = default)
    {
        var filtered = PlayerGames(playerId).ApplyFilters(query);

        var total = await filtered.CountAsync(ct);
        var items = await filtered
            .OrderByDescending(g => g.PlayedAt)
            .ThenByDescending(g => g.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<Game>(items, query.Page, query.PageSize, total);
    }

    public async Task<IReadOnlyList<ResultCountRow>> GetResultCountsAsync(
        int playerId, string? speed, CancellationToken ct = default)
    {
        var games = PlayerGames(playerId);
        if (speed is not null)
        {
            games = games.Where(g => g.Speed == speed);
        }

        // GROUP BY traduit par EF Core ; les totaux par couleur / cadence sont calculés ensuite côté service.
        return await games
            .GroupBy(g => new { g.PlayerColor, g.Speed, g.Result })
            .Select(group => new ResultCountRow(group.Key.PlayerColor, group.Key.Speed, group.Key.Result, group.Count()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OpeningStatsRow>> GetTopOpeningsAsync(
        int playerId, string? speed, int top, CancellationToken ct = default)
    {
        // Requête SQL écrite à la main (agrégation conditionnelle SUM/CASE).
        // Les valeurs interpolées {...} sont envoyées comme paramètres SQL (@p0, @p1...) :
        // EF Core ne concatène jamais ces valeurs dans le texte, donc pas d'injection SQL possible.
        return await db.Database.SqlQuery<OpeningStatsRow>($"""
            SELECT TOP ({top})
                g.OpeningFamily AS Family,
                COUNT(*) AS Games,
                SUM(CASE WHEN g.Result = 'Win'  THEN 1 ELSE 0 END) AS Wins,
                SUM(CASE WHEN g.Result = 'Draw' THEN 1 ELSE 0 END) AS Draws,
                SUM(CASE WHEN g.Result = 'Loss' THEN 1 ELSE 0 END) AS Losses
            FROM dbo.Games AS g
            WHERE g.PlayerId = {playerId}
              AND g.OpeningFamily IS NOT NULL
              AND ({speed} IS NULL OR g.Speed = {speed})
            GROUP BY g.OpeningFamily
            ORDER BY Games DESC, Wins DESC, Family
            """).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RatingPointRow>> GetRatingHistoryAsync(
        int playerId, string speed, CancellationToken ct = default)
    {
        // Fonction de fenêtrage ROW_NUMBER() : on garde, pour chaque jour, le classement
        // obtenu après la dernière partie classée de la journée.
        return await db.Database.SqlQuery<RatingPointRow>($"""
            WITH LastGameOfDay AS (
                SELECT
                    CAST(g.PlayedAt AS date) AS [Day],
                    g.PlayerRating + COALESCE(g.PlayerRatingDiff, 0) AS Rating,
                    ROW_NUMBER() OVER (
                        PARTITION BY CAST(g.PlayedAt AS date)
                        ORDER BY g.PlayedAt DESC) AS RowNumber
                FROM dbo.Games AS g
                WHERE g.PlayerId = {playerId}
                  AND g.Speed = {speed}
                  AND g.Rated = 1
                  AND g.PlayerRating IS NOT NULL
            )
            SELECT [Day], Rating
            FROM LastGameOfDay
            WHERE RowNumber = 1
            ORDER BY [Day]
            """).ToListAsync(ct);
    }

    private IQueryable<Game> PlayerGames(int playerId) =>
        db.Games.AsNoTracking().Where(g => g.PlayerId == playerId);
}
