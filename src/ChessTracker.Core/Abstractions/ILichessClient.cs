using ChessTracker.Core.Domain;

namespace ChessTracker.Core.Abstractions;

/// <summary>
/// Accès à l'API publique Lichess (https://lichess.org/api).
/// </summary>
public interface ILichessClient
{
    /// <summary>Profil public du joueur, ou <c>null</c> si le compte n'existe pas ou est fermé.</summary>
    Task<LichessUser?> GetUserAsync(string username, CancellationToken ct = default);

    /// <summary>Parties terminées du joueur, lues en flux (NDJSON) et converties en <see cref="Game"/>.</summary>
    IAsyncEnumerable<Game> GetGamesAsync(LichessGamesRequest request, CancellationToken ct = default);
}

public sealed record LichessUser(string Id, string Username);

/// <param name="Username">Identifiant Lichess (minuscules).</param>
/// <param name="Max">Nombre maximum de parties à récupérer.</param>
public sealed record LichessGamesRequest(string Username, int Max)
{
    /// <summary>Uniquement les parties commencées après cette date (UTC).</summary>
    public DateTime? Since { get; init; }

    /// <summary>Uniquement les parties commencées avant cette date (UTC).</summary>
    public DateTime? Until { get; init; }

    /// <summary>Ordre chronologique (sinon de la plus récente à la plus ancienne).</summary>
    public bool OldestFirst { get; init; }
}
