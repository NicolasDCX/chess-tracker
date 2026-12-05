using ChessTracker.Core.Domain;
using ChessTracker.Core.Models;
using ChessTracker.Infrastructure.Persistence.Repositories;
using ChessTracker.Tests.Fakes;

namespace ChessTracker.Tests.Infrastructure;

/// <summary>
/// Les filtres sont des expressions LINQ : on les vérifie ici sur une liste en mémoire
/// (EF Core les traduit ensuite en clause WHERE SQL).
/// </summary>
public class GameQueryExtensionsTests
{
    private static readonly List<Game> Games =
    [
        TestGames.Create("win-white-blitz", TestGames.Day1, GameResult.Win, PieceColor.White, "blitz"),
        TestGames.Create("loss-black-blitz", TestGames.Day1.AddDays(1), GameResult.Loss, PieceColor.Black, "blitz", "French Defense"),
        TestGames.Create("draw-white-rapid", TestGames.Day1.AddDays(2).AddHours(11), GameResult.Draw, PieceColor.White, "rapid", null),
    ];

    [Fact]
    public void ApplyFilters_EmptyQuery_ReturnsEverything() =>
        Assert.Equal(3, Filter(new GameQuery()).Count);

    [Fact]
    public void ApplyFilters_CombinesFilters()
    {
        var result = Filter(new GameQuery { Color = PieceColor.White, Speed = "blitz", Result = GameResult.Win });

        Assert.Equal(["win-white-blitz"], result);
    }

    [Fact]
    public void ApplyFilters_OpeningSearch_IgnoresGamesWithoutOpening()
    {
        var result = Filter(new GameQuery { Opening = "French" });

        Assert.Equal(["loss-black-blitz"], result);
    }

    [Fact]
    public void ApplyFilters_DateRange_IncludesTheWholeLastDay()
    {
        var day3 = DateOnly.FromDateTime(TestGames.Day1.AddDays(2));

        var result = Filter(new GameQuery { From = DateOnly.FromDateTime(TestGames.Day1.AddDays(1)), To = day3 });

        Assert.Equal(["loss-black-blitz", "draw-white-rapid"], result);
    }

    private static List<string> Filter(GameQuery query) =>
        Games.AsQueryable().ApplyFilters(query).Select(g => g.LichessId).ToList();
}
