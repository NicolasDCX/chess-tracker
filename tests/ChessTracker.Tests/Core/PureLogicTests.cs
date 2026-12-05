using ChessTracker.Core;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Exceptions;
using ChessTracker.Core.Models;
using ChessTracker.Core.Services;

namespace ChessTracker.Tests.Core;

public class LichessUsernameTests
{
    [Theory]
    [InlineData("Thibault", "thibault")]
    [InlineData("  DrNykterstein ", "drnykterstein")]
    [InlineData("a_b-c", "a_b-c")]
    public void Normalize_ValidUsername_ReturnsLowercaseId(string input, string expected) =>
        Assert.Equal(expected, LichessUsername.Normalize(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("_starts-with-underscore")]
    [InlineData("has space")]
    [InlineData("1234567890123456789012345678901")]
    [InlineData("../admin")]
    public void Normalize_InvalidUsername_Throws(string? input) =>
        Assert.Throws<InvalidRequestException>(() => LichessUsername.Normalize(input));
}

public class GameQueryTests
{
    [Fact]
    public void Normalize_ClampsPagingAndIgnoresBlankText()
    {
        var query = new GameQuery { Page = -3, PageSize = 1000, Speed = "  ", Opening = " Sicilian " }.Normalize();

        Assert.Equal(1, query.Page);
        Assert.Equal(GameQuery.MaxPageSize, query.PageSize);
        Assert.Null(query.Speed);
        Assert.Equal("Sicilian", query.Opening);
    }

    [Fact]
    public void Normalize_FromAfterTo_Throws()
    {
        var query = new GameQuery { From = new DateOnly(2026, 2, 1), To = new DateOnly(2026, 1, 1) };

        Assert.Throws<InvalidRequestException>(query.Normalize);
    }
}

public class StatsCalculatorTests
{
    [Fact]
    public void Breakdown_ComputesWinRateAndScore()
    {
        var result = StatsCalculator.Breakdown(wins: 2, draws: 1, losses: 3);

        Assert.Equal(6, result.Games);
        Assert.Equal(33.3, result.WinRate);   // 2 / 6
        Assert.Equal(41.7, result.ScoreRate); // (2 + 0,5) / 6
    }

    [Fact]
    public void Breakdown_NoGames_ReturnsZeroWithoutDividingByZero()
    {
        var result = StatsCalculator.Breakdown(0, 0, 0);

        Assert.Equal(0, result.WinRate);
        Assert.Equal(0, result.ScoreRate);
    }

    [Fact]
    public void GroupBy_SortsGroupsByNumberOfGames()
    {
        ResultCountRow[] rows =
        [
            new(PieceColor.White, "bullet", GameResult.Win, 1),
            new(PieceColor.White, "blitz", GameResult.Win, 3),
            new(PieceColor.Black, "blitz", GameResult.Loss, 2),
        ];

        var groups = StatsCalculator.GroupBy(rows, row => row.Speed);

        Assert.Equal(["blitz", "bullet"], groups.Select(g => g.Key));
        Assert.Equal(5, groups[0].Results.Games);
        Assert.Equal(60, groups[0].Results.WinRate);
    }
}

public class GameMappingsTests
{
    [Theory]
    [InlineData(180, 2, "3+2")]
    [InlineData(600, 0, "10+0")]
    [InlineData(30, 0, "½+0")]
    [InlineData(15, 0, "¼+0")]
    [InlineData(90, 1, "1.5+1")]
    public void FormatTimeControl_UsesLichessNotation(int initial, int increment, string expected) =>
        Assert.Equal(expected, GameMappings.FormatTimeControl(initial, increment));

    [Fact]
    public void FormatTimeControl_Correspondence_ReturnsNull() =>
        Assert.Null(GameMappings.FormatTimeControl(null, null));
}
