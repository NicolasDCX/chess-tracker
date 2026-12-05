using System.Text.Json;
using ChessTracker.Core.Domain;
using ChessTracker.Infrastructure.Lichess;

namespace ChessTracker.Tests.Infrastructure;

public class LichessGameMapperTests
{
    // Partie réelle (simplifiée) au format renvoyé par https://lichess.org/api/games/user/{username}
    private const string BlackThibault = """{"user":{"name":"thibault","id":"thibault"},"rating":1760,"ratingDiff":7}""";

    private const string SampleGame = """
        {"id":"aNOuNf2n","rated":true,"variant":"standard","speed":"blitz","createdAt":1796477165557,
         "status":"resign",
         "players":{"white":{"user":{"name":"jerzy1","id":"jerzy1"},"rating":1848,"ratingDiff":-7},
                    "black":{"user":{"name":"thibault","id":"thibault"},"rating":1760,"ratingDiff":7}},
         "winner":"black",
         "opening":{"eco":"B22","name":"Sicilian Defense: Alapin Variation","ply":3},
         "moves":"e4 c5 c3 Nc6 d4",
         "clock":{"initial":300,"increment":3,"totalTime":420}}
        """;

    [Fact]
    public void Map_GameFromBlackPerspective_MapsAllFields()
    {
        var game = LichessGameMapper.Map(Parse(SampleGame), "thibault");

        Assert.NotNull(game);
        Assert.Equal("aNOuNf2n", game.LichessId);
        Assert.Equal(new DateTime(2026, 12, 5, 13, 26, 5, 557, DateTimeKind.Utc), game.PlayedAt);
        Assert.Equal(PieceColor.Black, game.PlayerColor);
        Assert.Equal(GameResult.Win, game.Result);
        Assert.Equal(1760, game.PlayerRating);
        Assert.Equal(7, game.PlayerRatingDiff);
        Assert.Equal("jerzy1", game.OpponentName);
        Assert.Equal(1848, game.OpponentRating);
        Assert.Equal("B22", game.OpeningEco);
        Assert.Equal("Sicilian Defense", game.OpeningFamily);
        Assert.Equal(3, game.MoveCount);
        Assert.Equal(300, game.ClockInitialSeconds);
        Assert.Equal(3, game.ClockIncrementSeconds);
    }

    [Fact]
    public void Map_SameGameForTheOpponent_IsALoss()
    {
        var game = LichessGameMapper.Map(Parse(SampleGame), "jerzy1");

        Assert.Equal(PieceColor.White, game!.PlayerColor);
        Assert.Equal(GameResult.Loss, game.Result);
        Assert.Equal("thibault", game.OpponentName);
    }

    [Fact]
    public void Map_GameAgainstStockfish_NamesTheAiLevel()
    {
        var json = Parse(SampleGame.Replace(BlackThibault, """{"aiLevel":5}"""));

        var game = LichessGameMapper.Map(json, "jerzy1");

        Assert.Equal("Stockfish niveau 5", game!.OpponentName);
        Assert.Null(game.OpponentRating);
    }

    [Theory]
    [InlineData("aborted")]
    [InlineData("noStart")]
    [InlineData("started")]
    public void Map_GameNotPlayed_IsIgnored(string status)
    {
        var json = Parse(SampleGame.Replace("\"resign\"", $"\"{status}\""));

        Assert.Null(LichessGameMapper.Map(json, "thibault"));
    }

    [Fact]
    public void Map_PlayerNotInGame_IsIgnored() =>
        Assert.Null(LichessGameMapper.Map(Parse(SampleGame), "someone-else"));

    [Theory]
    [InlineData(null, PieceColor.White, GameResult.Draw)]
    [InlineData("white", PieceColor.White, GameResult.Win)]
    [InlineData("white", PieceColor.Black, GameResult.Loss)]
    [InlineData("black", PieceColor.Black, GameResult.Win)]
    public void ToResult_DependsOnWinnerAndColor(string? winner, PieceColor color, GameResult expected) =>
        Assert.Equal(expected, LichessGameMapper.ToResult(winner, color));

    [Theory]
    [InlineData("Sicilian Defense: Najdorf Variation", "Sicilian Defense")]
    [InlineData("Queen's Gambit Declined", "Queen's Gambit Declined")]
    [InlineData("  ", null)]
    [InlineData(null, null)]
    public void ToOpeningFamily_KeepsTextBeforeColon(string? name, string? expected) =>
        Assert.Equal(expected, LichessGameMapper.ToOpeningFamily(name));

    [Theory]
    [InlineData("", 0)]
    [InlineData("e4", 1)]
    [InlineData("e4 e5", 1)]
    [InlineData("e4 e5 Nf3", 2)]
    public void CountFullMoves_CountsWhiteAndBlackPliesAsOneMove(string moves, int expected) =>
        Assert.Equal(expected, LichessGameMapper.CountFullMoves(moves));

    private static LichessGameJson Parse(string json) =>
        JsonSerializer.Deserialize<LichessGameJson>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
}
