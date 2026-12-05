using System.Globalization;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;

namespace ChessTracker.Core.Services;

public static class GameMappings
{
    public static GameDto ToDto(this Game game) => new(
        game.LichessId,
        $"https://lichess.org/{game.LichessId}/{(game.PlayerColor == PieceColor.White ? "white" : "black")}",
        game.PlayedAt,
        game.Rated,
        game.Variant,
        game.Speed,
        FormatTimeControl(game.ClockInitialSeconds, game.ClockIncrementSeconds),
        game.PlayerColor,
        game.Result,
        game.Status,
        game.PlayerRating,
        game.PlayerRatingDiff,
        game.OpponentName,
        game.OpponentRating,
        game.OpeningEco,
        game.OpeningName,
        game.MoveCount);

    /// <summary>
    /// Cadence au format Lichess « minutes+incrément » : 180 s + 2 → « 3+2 », 30 s + 0 → « ½+0 ».
    /// Les parties par correspondance n'ont pas d'horloge : <c>null</c>.
    /// </summary>
    public static string? FormatTimeControl(int? initialSeconds, int? incrementSeconds)
    {
        if (initialSeconds is not { } initial)
        {
            return null;
        }

        var minutes = initial switch
        {
            15 => "¼",
            30 => "½",
            45 => "¾",
            _ => (initial / 60.0).ToString("0.##", CultureInfo.InvariantCulture),
        };

        return $"{minutes}+{incrementSeconds ?? 0}";
    }
}
