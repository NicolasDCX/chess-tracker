using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;
using ChessTracker.Core.Exceptions;

namespace ChessTracker.Core.Services;

public interface IStatsService
{
    /// <param name="speed">Cadence (blitz, rapid...) pour filtrer les statistiques ; <c>null</c> = toutes.</param>
    Task<PlayerStatsDto> GetStatsAsync(string username, string? speed, CancellationToken ct = default);
}

public sealed class StatsService(IPlayerRepository players, IGameRepository games) : IStatsService
{
    public const int TopOpeningsCount = 10;

    public async Task<PlayerStatsDto> GetStatsAsync(string username, string? speed, CancellationToken ct = default)
    {
        var lichessId = LichessUsername.Normalize(username);
        var player = await players.GetByUsernameAsync(lichessId, ct) ?? throw PlayerNotFoundException.NotTracked(lichessId);
        speed = string.IsNullOrWhiteSpace(speed) ? null : speed.Trim();

        var counts = await games.GetResultCountsAsync(player.Id, speed, ct);
        var byColor = StatsCalculator.GroupBy(counts, row => row.Color == PieceColor.White ? "white" : "black");
        var bySpeed = StatsCalculator.GroupBy(counts, row => row.Speed);

        var openings = await games.GetTopOpeningsAsync(player.Id, speed, TopOpeningsCount, ct);
        var topOpenings = openings
            .Select(row => new OpeningStatsDto(row.Family, StatsCalculator.Breakdown(row.Wins, row.Draws, row.Losses)))
            .ToList();

        // Le classement Lichess est propre à chaque cadence : sans filtre, on prend la plus jouée.
        var ratingSpeed = speed ?? bySpeed.FirstOrDefault()?.Key;
        var ratingHistory = ratingSpeed is null
            ? []
            : (await games.GetRatingHistoryAsync(player.Id, ratingSpeed, ct))
                .Select(point => new RatingPointDto(point.Day, point.Rating))
                .ToList();

        return new PlayerStatsDto(
            player.Username,
            speed,
            StatsCalculator.Breakdown(counts),
            byColor,
            bySpeed,
            topOpenings,
            ratingSpeed,
            ratingHistory);
    }
}
