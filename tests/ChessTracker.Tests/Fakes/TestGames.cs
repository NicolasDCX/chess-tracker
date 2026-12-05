using ChessTracker.Core.Domain;

namespace ChessTracker.Tests.Fakes;

internal static class TestGames
{
    public static readonly DateTime Day1 = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public static Game Create(
        string lichessId,
        DateTime? playedAt = null,
        GameResult result = GameResult.Win,
        PieceColor color = PieceColor.White,
        string speed = "blitz",
        string? openingName = "Sicilian Defense: Najdorf Variation") => new()
        {
            LichessId = lichessId,
            PlayedAt = playedAt ?? Day1,
            Result = result,
            PlayerColor = color,
            Speed = speed,
            Rated = true,
            Status = "resign",
            OpponentName = "opponent",
            OpeningName = openingName,
            OpeningFamily = openingName?.Split(':')[0],
        };

    /// <summary>Une partie par jour à partir du <see cref="Day1"/> : id "g1", "g2"...</summary>
    public static List<Game> OnePerDay(int count) =>
        Enumerable.Range(1, count).Select(i => Create($"g{i}", Day1.AddDays(i - 1))).ToList();
}
