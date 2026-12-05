using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;
using ChessTracker.Core.Models;
using ChessTracker.Infrastructure.Persistence.Repositories;

namespace ChessTracker.Tests.Fakes;

/// <summary>
/// Implémentation en mémoire des repositories, pour tester les services sans base de données.
/// </summary>
internal sealed class InMemoryChessStore : IPlayerRepository, IGameRepository, IUnitOfWork
{
    private int _nextPlayerId = 1;
    private int _nextGameId = 1;

    public List<Player> Players { get; } = [];

    public List<Game> Games { get; } = [];

    public int SaveChangesCount { get; private set; }

    public Player AddPlayer(string username, params Game[] games)
    {
        var player = new Player { Username = username, DisplayName = username };
        Add(player);
        foreach (var game in games)
        {
            game.Player = player;
        }

        AddRange(games);
        return player;
    }

    // --- IPlayerRepository ---

    public Task<Player?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        Task.FromResult(Players.FirstOrDefault(p => p.Username == username));

    public Task<IReadOnlyList<PlayerSummaryDto>> GetSummariesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PlayerSummaryDto>>(Players.Select(ToSummary).ToList());

    public Task<PlayerSummaryDto?> GetSummaryAsync(string username, CancellationToken ct = default) =>
        Task.FromResult(Players.Where(p => p.Username == username).Select(ToSummary).FirstOrDefault());

    public void Add(Player player)
    {
        player.Id = _nextPlayerId++;
        Players.Add(player);
    }

    public void Remove(Player player)
    {
        Players.Remove(player);
        Games.RemoveAll(g => g.PlayerId == player.Id);
    }

    // --- IGameRepository ---

    public Task<GameDateRange?> GetDateRangeAsync(int playerId, CancellationToken ct = default)
    {
        var games = Of(playerId).ToList();
        return Task.FromResult(games.Count == 0
            ? null
            : new GameDateRange(games.Min(g => g.PlayedAt), games.Max(g => g.PlayedAt)));
    }

    public Task<IReadOnlySet<string>> GetExistingLichessIdsAsync(
        int playerId, IReadOnlyCollection<string> lichessIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlySet<string>>(
            Of(playerId).Select(g => g.LichessId).Where(lichessIds.Contains).ToHashSet());

    public void AddRange(IEnumerable<Game> games)
    {
        foreach (var game in games)
        {
            game.Id = _nextGameId++;
            game.PlayerId = game.Player?.Id ?? game.PlayerId;
            Games.Add(game);
        }
    }

    public Task<int> CountAsync(int playerId, CancellationToken ct = default) =>
        Task.FromResult(Of(playerId).Count());

    public Task<PagedResult<Game>> SearchAsync(int playerId, GameQuery query, CancellationToken ct = default)
    {
        var filtered = Of(playerId).AsQueryable().ApplyFilters(query).OrderByDescending(g => g.PlayedAt).ToList();
        var items = filtered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<Game>(items, query.Page, query.PageSize, filtered.Count));
    }

    public Task<IReadOnlyList<ResultCountRow>> GetResultCountsAsync(int playerId, string? speed, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ResultCountRow>>(
            Of(playerId, speed)
                .GroupBy(g => new { g.PlayerColor, g.Speed, g.Result })
                .Select(group => new ResultCountRow(group.Key.PlayerColor, group.Key.Speed, group.Key.Result, group.Count()))
                .ToList());

    public Task<IReadOnlyList<OpeningStatsRow>> GetTopOpeningsAsync(int playerId, string? speed, int top, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OpeningStatsRow>>(
            Of(playerId, speed)
                .Where(g => g.OpeningFamily != null)
                .GroupBy(g => g.OpeningFamily!)
                .Select(group => new OpeningStatsRow
                {
                    Family = group.Key,
                    Games = group.Count(),
                    Wins = group.Count(g => g.Result == GameResult.Win),
                    Draws = group.Count(g => g.Result == GameResult.Draw),
                    Losses = group.Count(g => g.Result == GameResult.Loss),
                })
                .OrderByDescending(row => row.Games)
                .Take(top)
                .ToList());

    public Task<IReadOnlyList<RatingPointRow>> GetRatingHistoryAsync(int playerId, string speed, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RatingPointRow>>(
            Of(playerId, speed)
                .Where(g => g.Rated && g.PlayerRating != null)
                .GroupBy(g => DateOnly.FromDateTime(g.PlayedAt))
                .Select(day => day.OrderByDescending(g => g.PlayedAt).First())
                .Select(g => new RatingPointRow
                {
                    Day = DateOnly.FromDateTime(g.PlayedAt),
                    Rating = g.PlayerRating!.Value + (g.PlayerRatingDiff ?? 0),
                })
                .OrderBy(point => point.Day)
                .ToList());

    // --- IUnitOfWork ---

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.FromResult(0);
    }

    private IEnumerable<Game> Of(int playerId, string? speed = null) =>
        Games.Where(g => g.PlayerId == playerId && (speed == null || g.Speed == speed));

    private PlayerSummaryDto ToSummary(Player player)
    {
        var games = Of(player.Id).ToList();
        return new PlayerSummaryDto(
            player.Username,
            player.DisplayName,
            games.Count,
            games.Count == 0 ? null : games.Max(g => g.PlayedAt),
            player.LastImportedAt);
    }
}
