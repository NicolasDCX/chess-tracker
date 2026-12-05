using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;
using ChessTracker.Core.Exceptions;
using ChessTracker.Core.Models;
using Microsoft.Extensions.Logging;

namespace ChessTracker.Core.Services;

public interface IGameImportService
{
    /// <summary>Importe (ou complète) les parties d'un joueur depuis Lichess.</summary>
    /// <param name="maxGames">Nombre maximum de parties à récupérer lors de cet import.</param>
    Task<ImportResultDto> ImportAsync(string username, int? maxGames, CancellationToken ct = default);
}

/// <summary>
/// Import incrémental : chaque appel récupère au plus <c>maxGames</c> parties, en priorité
/// les plus récentes que la dernière connue, puis en remontant dans l'historique.
/// Des imports successifs finissent donc par couvrir tout l'historique, sans trou ni doublon.
/// </summary>
public sealed class GameImportService(
    ILichessClient lichess,
    IPlayerRepository players,
    IGameRepository games,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<GameImportService> logger) : IGameImportService
{
    public const int DefaultMaxGames = 100;
    public const int MaxGamesLimit = 500;

    public async Task<ImportResultDto> ImportAsync(string username, int? maxGames, CancellationToken ct = default)
    {
        var lichessId = LichessUsername.Normalize(username);
        var budget = Math.Clamp(maxGames ?? DefaultMaxGames, 1, MaxGamesLimit);
        var now = clock.GetUtcNow().UtcDateTime;

        var player = await players.GetByUsernameAsync(lichessId, ct);
        var isNewPlayer = player is null;
        if (player is null)
        {
            var user = await lichess.GetUserAsync(lichessId, ct)
                ?? throw PlayerNotFoundException.NotOnLichess(username.Trim());

            player = new Player { Username = user.Id, DisplayName = user.Username, CreatedAt = now };
            players.Add(player);
        }

        var knownRange = isNewPlayer ? null : await games.GetDateRangeAsync(player.Id, ct);
        var fetched = await FetchGamesAsync(player.Username, knownRange, budget, ct);

        // Filet de sécurité contre les doublons (bornes since/until, imports concurrents...).
        var existingIds = isNewPlayer
            ? new HashSet<string>()
            : await games.GetExistingLichessIdsAsync(player.Id, fetched.Select(g => g.LichessId).ToList(), ct);

        var newGames = fetched
            .Where(g => !existingIds.Contains(g.LichessId))
            .DistinctBy(g => g.LichessId)
            .ToList();

        foreach (var game in newGames)
        {
            game.Player = player;
        }

        games.AddRange(newGames);
        player.LastImportedAt = now;
        await unitOfWork.SaveChangesAsync(ct);

        var total = await games.CountAsync(player.Id, ct);
        logger.LogInformation(
            "Import Lichess de {Username} : {Imported} nouvelles parties, {Skipped} ignorées, {Total} au total",
            player.Username, newGames.Count, fetched.Count - newGames.Count, total);

        return new ImportResultDto(
            player.Username, player.DisplayName, newGames.Count, fetched.Count - newGames.Count, total, now);
    }

    private async Task<List<Game>> FetchGamesAsync(
        string username, GameDateRange? knownRange, int budget, CancellationToken ct)
    {
        if (knownRange is null)
        {
            // Premier import : les parties les plus récentes.
            return await CollectAsync(new LichessGamesRequest(username, budget), ct);
        }

        // 1. Parties jouées depuis la plus récente connue, dans l'ordre chronologique :
        //    si elles dépassent le budget, l'import suivant reprendra exactement là où on s'est arrêté.
        var newer = await CollectAsync(
            new LichessGamesRequest(username, budget) { Since = knownRange.Latest.AddMilliseconds(1), OldestFirst = true },
            ct);

        var remaining = budget - newer.Count;
        if (remaining <= 0)
        {
            return newer;
        }

        // 2. Budget restant : on remonte l'historique avant la plus ancienne partie connue.
        var older = await CollectAsync(
            new LichessGamesRequest(username, remaining) { Until = knownRange.Earliest.AddMilliseconds(-1) },
            ct);

        return [.. newer, .. older];
    }

    private async Task<List<Game>> CollectAsync(LichessGamesRequest request, CancellationToken ct)
    {
        var result = new List<Game>();
        await foreach (var game in lichess.GetGamesAsync(request, ct))
        {
            result.Add(game);
        }

        return result;
    }
}
