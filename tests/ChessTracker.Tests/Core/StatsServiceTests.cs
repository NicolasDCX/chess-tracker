using ChessTracker.Core.Domain;
using ChessTracker.Core.Exceptions;
using ChessTracker.Core.Services;
using ChessTracker.Tests.Fakes;

namespace ChessTracker.Tests.Core;

public class StatsServiceTests
{
    private readonly InMemoryChessStore _store = new();
    private readonly StatsService _service;

    public StatsServiceTests()
    {
        _service = new StatsService(_store, _store);
    }

    [Fact]
    public async Task GetStatsAsync_AggregatesResultsByColorSpeedAndOpening()
    {
        _store.AddPlayer(
            "thibault",
            TestGames.Create("g1", result: GameResult.Win, color: PieceColor.White, speed: "blitz"),
            TestGames.Create("g2", result: GameResult.Loss, color: PieceColor.Black, speed: "blitz"),
            TestGames.Create("g3", result: GameResult.Draw, color: PieceColor.White, speed: "rapid", openingName: "French Defense: Winawer"),
            TestGames.Create("g4", result: GameResult.Win, color: PieceColor.Black, speed: "blitz"));

        var stats = await _service.GetStatsAsync("thibault", speed: null);

        Assert.Equal(4, stats.Overall.Games);
        Assert.Equal(50, stats.Overall.WinRate);
        Assert.Equal(62.5, stats.Overall.ScoreRate);
        Assert.Equal(["blitz", "rapid"], stats.BySpeed.Select(s => s.Key));
        Assert.Equal(["black", "white"], stats.ByColor.Select(c => c.Key)); // 2 parties chacun : ordre alphabétique
        Assert.Equal("Sicilian Defense", stats.TopOpenings[0].Family);
        Assert.Equal(3, stats.TopOpenings[0].Results.Games);
    }

    [Fact]
    public async Task GetStatsAsync_WithoutSpeed_UsesMostPlayedSpeedForRatingHistory()
    {
        var blitz = TestGames.Create("g1", speed: "blitz");
        blitz.PlayerRating = 1500;
        blitz.PlayerRatingDiff = 8;
        _store.AddPlayer("thibault", blitz, TestGames.Create("g2", speed: "blitz"), TestGames.Create("g3", speed: "bullet"));

        var stats = await _service.GetStatsAsync("thibault", speed: null);

        Assert.Null(stats.Speed);
        Assert.Equal("blitz", stats.RatingSpeed);
        var point = Assert.Single(stats.RatingHistory);
        Assert.Equal(1508, point.Rating);
    }

    [Fact]
    public async Task GetStatsAsync_WithSpeed_FiltersEveryStatistic()
    {
        _store.AddPlayer("thibault", TestGames.Create("g1", speed: "blitz"), TestGames.Create("g2", speed: "bullet"));

        var stats = await _service.GetStatsAsync("thibault", speed: " bullet ");

        Assert.Equal("bullet", stats.Speed);
        Assert.Equal(1, stats.Overall.Games);
        Assert.Equal("bullet", Assert.Single(stats.BySpeed).Key);
    }

    [Fact]
    public async Task GetStatsAsync_PlayerWithoutGames_ReturnsEmptyStats()
    {
        _store.AddPlayer("thibault");

        var stats = await _service.GetStatsAsync("thibault", speed: null);

        Assert.Equal(0, stats.Overall.Games);
        Assert.Equal(0, stats.Overall.WinRate);
        Assert.Null(stats.RatingSpeed);
        Assert.Empty(stats.RatingHistory);
    }

    [Fact]
    public async Task GetStatsAsync_UntrackedPlayer_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<PlayerNotFoundException>(() => _service.GetStatsAsync("unknown", null));
    }
}
