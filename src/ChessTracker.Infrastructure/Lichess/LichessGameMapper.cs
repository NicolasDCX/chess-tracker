using ChessTracker.Core.Domain;

namespace ChessTracker.Infrastructure.Lichess;

/// <summary>
/// Convertit une partie Lichess (vue neutre blanc/noir) en <see cref="Game"/> vue par le joueur suivi.
/// </summary>
internal static class LichessGameMapper
{
    // Parties sans intérêt statistique : jamais commencées ou annulées dans les premiers coups.
    private static readonly HashSet<string> IgnoredStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "created", "started", "aborted", "noStart" };

    /// <returns>La partie, ou <c>null</c> si elle doit être ignorée.</returns>
    public static Game? Map(LichessGameJson json, string username)
    {
        if (json.Players is null || string.IsNullOrEmpty(json.Status) || IgnoredStatuses.Contains(json.Status))
        {
            return null;
        }

        var isWhite = IsPlayedBy(json.Players.White, username);
        var isBlack = IsPlayedBy(json.Players.Black, username);
        if (isWhite == isBlack)
        {
            return null; // Le joueur suivi n'apparaît pas dans la partie : donnée incohérente.
        }

        var color = isWhite ? PieceColor.White : PieceColor.Black;
        var me = isWhite ? json.Players.White! : json.Players.Black!;
        var opponent = isWhite ? json.Players.Black : json.Players.White;

        return new Game
        {
            LichessId = json.Id,
            PlayedAt = DateTimeOffset.FromUnixTimeMilliseconds(json.CreatedAt).UtcDateTime,
            Rated = json.Rated,
            Variant = json.Variant ?? "standard",
            Speed = json.Speed ?? "unknown",
            PlayerColor = color,
            Result = ToResult(json.Winner, color),
            Status = json.Status,
            PlayerRating = me.Rating,
            PlayerRatingDiff = me.RatingDiff,
            OpponentName = Truncate(OpponentName(opponent), 50)!,
            OpponentRating = opponent?.Rating,
            OpeningEco = json.Opening?.Eco,
            OpeningName = Truncate(json.Opening?.Name, 150),
            OpeningFamily = Truncate(ToOpeningFamily(json.Opening?.Name), 100),
            MoveCount = CountFullMoves(json.Moves),
            ClockInitialSeconds = json.Clock?.Initial,
            ClockIncrementSeconds = json.Clock?.Increment,
        };
    }

    /// <summary>Pas de vainqueur = nulle (pat, accord, répétition, matériel insuffisant...).</summary>
    public static GameResult ToResult(string? winner, PieceColor color)
    {
        if (string.IsNullOrEmpty(winner))
        {
            return GameResult.Draw;
        }

        var winnerColor = string.Equals(winner, "white", StringComparison.OrdinalIgnoreCase)
            ? PieceColor.White
            : PieceColor.Black;

        return winnerColor == color ? GameResult.Win : GameResult.Loss;
    }

    /// <summary>« Sicilian Defense: Najdorf Variation » → « Sicilian Defense ».</summary>
    public static string? ToOpeningFamily(string? openingName)
    {
        if (string.IsNullOrWhiteSpace(openingName))
        {
            return null;
        }

        var separator = openingName.IndexOf(':');
        return (separator < 0 ? openingName : openingName[..separator]).Trim();
    }

    /// <summary>« e4 e5 Nf3 » = 3 demi-coups = 2 coups complets.</summary>
    public static int CountFullMoves(string? moves)
    {
        if (string.IsNullOrWhiteSpace(moves))
        {
            return 0;
        }

        var plies = moves.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return (plies + 1) / 2;
    }

    private static bool IsPlayedBy(LichessPlayerJson? side, string username) =>
        string.Equals(side?.User?.Id, username, StringComparison.OrdinalIgnoreCase);

    private static string OpponentName(LichessPlayerJson? opponent) => opponent switch
    {
        { User.Name: { } name } => name,
        { AiLevel: { } level } => $"Stockfish niveau {level}",
        _ => "Anonyme",
    };

    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}
