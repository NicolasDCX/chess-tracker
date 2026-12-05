using System.Runtime.CompilerServices;
using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;

namespace ChessTracker.Tests.Fakes;

/// <summary>
/// Simule Lichess : un compte et son historique de parties, avec les filtres since / until / sort / max.
/// Les requêtes reçues sont enregistrées pour que les tests puissent les vérifier.
/// </summary>
internal sealed class FakeLichessClient : ILichessClient
{
    public LichessUser? User { get; set; } = new("thibault", "Thibault");

    public List<Game> GamesOnLichess { get; } = [];

    public List<LichessGamesRequest> Requests { get; } = [];

    public Task<LichessUser?> GetUserAsync(string username, CancellationToken ct = default) =>
        Task.FromResult(User?.Id == username ? User : null);

    public async IAsyncEnumerable<Game> GetGamesAsync(
        LichessGamesRequest request, [EnumeratorCancellation] CancellationToken ct = default)
    {
        Requests.Add(request);
        await Task.Yield();

        var games = GamesOnLichess.AsEnumerable();
        if (request.Since is { } since)
        {
            games = games.Where(g => g.PlayedAt >= since);
        }

        if (request.Until is { } until)
        {
            games = games.Where(g => g.PlayedAt <= until);
        }

        games = request.OldestFirst ? games.OrderBy(g => g.PlayedAt) : games.OrderByDescending(g => g.PlayedAt);

        foreach (var game in games.Take(request.Max))
        {
            // Nouvelle instance à chaque appel, comme une vraie désérialisation JSON.
            yield return TestGames.Create(game.LichessId, game.PlayedAt, game.Result, game.PlayerColor, game.Speed, game.OpeningName);
        }
    }
}
