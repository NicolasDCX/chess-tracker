namespace ChessTracker.Infrastructure.Lichess;

// Sous-ensemble du JSON renvoyé par l'API Lichess (seuls les champs utiles sont déclarés).
// Exemple de partie : https://lichess.org/api#tag/Games/operation/apiGamesUser

internal sealed record LichessGameJson(
    string Id,
    bool Rated,
    string? Variant,
    string? Speed,
    long CreatedAt,
    string? Status,
    LichessPlayersJson? Players,
    string? Winner,
    LichessOpeningJson? Opening,
    string? Moves,
    LichessClockJson? Clock);

internal sealed record LichessPlayersJson(LichessPlayerJson? White, LichessPlayerJson? Black);

/// <param name="AiLevel">Renseigné quand le camp est joué par Stockfish (niveau 1 à 8).</param>
internal sealed record LichessPlayerJson(LichessUserRefJson? User, int? Rating, int? RatingDiff, int? AiLevel);

internal sealed record LichessUserRefJson(string Id, string Name);

internal sealed record LichessOpeningJson(string? Eco, string? Name);

internal sealed record LichessClockJson(int Initial, int Increment);

internal sealed record LichessUserJson(string Id, string Username, bool? Disabled);
