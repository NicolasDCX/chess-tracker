using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;
using ChessTracker.Core.Models;

namespace ChessTracker.Core.Abstractions;

// Interfaces de la couche d'accès aux données, implémentées dans ChessTracker.Infrastructure.
// Les services métier n'ont ainsi aucune dépendance vers EF Core et se testent avec des fakes.

public interface IPlayerRepository
{
    Task<Player?> GetByUsernameAsync(string username, CancellationToken ct = default);

    Task<IReadOnlyList<PlayerSummaryDto>> GetSummariesAsync(CancellationToken ct = default);

    Task<PlayerSummaryDto?> GetSummaryAsync(string username, CancellationToken ct = default);

    void Add(Player player);

    void Remove(Player player);
}

public interface IGameRepository
{
    Task<GameDateRange?> GetDateRangeAsync(int playerId, CancellationToken ct = default);

    Task<IReadOnlySet<string>> GetExistingLichessIdsAsync(
        int playerId, IReadOnlyCollection<string> lichessIds, CancellationToken ct = default);

    void AddRange(IEnumerable<Game> games);

    Task<int> CountAsync(int playerId, CancellationToken ct = default);

    Task<PagedResult<Game>> SearchAsync(int playerId, GameQuery query, CancellationToken ct = default);

    Task<IReadOnlyList<ResultCountRow>> GetResultCountsAsync(int playerId, string? speed, CancellationToken ct = default);

    Task<IReadOnlyList<OpeningStatsRow>> GetTopOpeningsAsync(int playerId, string? speed, int top, CancellationToken ct = default);

    Task<IReadOnlyList<RatingPointRow>> GetRatingHistoryAsync(int playerId, string speed, CancellationToken ct = default);
}

/// <summary>Valide en une seule transaction les changements faits via les repositories.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
