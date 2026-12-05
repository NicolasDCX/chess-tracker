using ChessTracker.Core.Exceptions;
using ChessTracker.Core.Services;
using ChessTracker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace ChessTracker.Tests.Core;

public class GameImportServiceTests
{
    private readonly FakeLichessClient _lichess = new();
    private readonly InMemoryChessStore _store = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 6, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly GameImportService _service;

    public GameImportServiceTests()
    {
        _service = new GameImportService(
            _lichess, _store, _store, _store, _clock, NullLogger<GameImportService>.Instance);
    }

    [Fact]
    public async Task ImportAsync_FirstImport_CreatesPlayerAndStoresMostRecentGames()
    {
        _lichess.GamesOnLichess.AddRange(TestGames.OnePerDay(10));

        var result = await _service.ImportAsync("Thibault", maxGames: 4);

        var player = Assert.Single(_store.Players);
        Assert.Equal("thibault", player.Username);
        Assert.Equal("Thibault", player.DisplayName);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, player.LastImportedAt);
        Assert.Equal(["g10", "g9", "g8", "g7"], _store.Games.Select(g => g.LichessId));
        Assert.All(_store.Games, g => Assert.Equal(player.Id, g.PlayerId));
        Assert.Equal(4, result.ImportedCount);
        Assert.Equal(4, result.TotalGames);
        Assert.Equal(1, _store.SaveChangesCount);
    }

    [Fact]
    public async Task ImportAsync_NextImport_FetchesNewGamesFirstThenOlderOnesWithRemainingBudget()
    {
        _lichess.GamesOnLichess.AddRange(TestGames.OnePerDay(10));
        await _service.ImportAsync("thibault", maxGames: 4);           // g7..g10
        _lichess.GamesOnLichess.Add(TestGames.Create("g11", TestGames.Day1.AddDays(10)));
        _lichess.Requests.Clear();

        var result = await _service.ImportAsync("thibault", maxGames: 4);

        // 1 nouvelle partie (g11) + 3 plus anciennes (g6, g5, g4), sans trou dans l'historique.
        Assert.Equal(4, result.ImportedCount);
        Assert.Equal(8, result.TotalGames);
        Assert.Equal(
            Enumerable.Range(4, 8).Select(i => $"g{i}").Order(),
            _store.Games.Select(g => g.LichessId).Order());

        Assert.Collection(
            _lichess.Requests,
            newer =>
            {
                Assert.True(newer.OldestFirst);
                Assert.Equal(TestGames.Day1.AddDays(9).AddMilliseconds(1), newer.Since);
                Assert.Equal(4, newer.Max);
            },
            older =>
            {
                Assert.False(older.OldestFirst);
                Assert.Equal(TestGames.Day1.AddDays(6).AddMilliseconds(-1), older.Until);
                Assert.Equal(3, older.Max);
            });
    }

    [Fact]
    public async Task ImportAsync_WhenNewGamesFillTheBudget_DoesNotFetchOlderGames()
    {
        _lichess.GamesOnLichess.AddRange(TestGames.OnePerDay(2));
        await _service.ImportAsync("thibault", maxGames: 2);
        _lichess.GamesOnLichess.AddRange(Enumerable.Range(3, 5).Select(i => TestGames.Create($"g{i}", TestGames.Day1.AddDays(i))));
        _lichess.Requests.Clear();

        var result = await _service.ImportAsync("thibault", maxGames: 3);

        Assert.Single(_lichess.Requests);
        Assert.Equal(["g3", "g4", "g5"], _store.Games.Skip(2).Select(g => g.LichessId));
        Assert.Equal(3, result.ImportedCount);
    }

    [Fact]
    public async Task ImportAsync_GameAlreadyStored_IsSkipped()
    {
        _lichess.GamesOnLichess.AddRange(TestGames.OnePerDay(3));
        _store.AddPlayer("thibault", TestGames.Create("g2", TestGames.Day1.AddDays(1)));
        // Partie déjà stockée mais renvoyée par Lichess (ex. borne since identique) : ne doit pas être dupliquée.
        _lichess.GamesOnLichess.Add(TestGames.Create("g2", TestGames.Day1.AddDays(2)));

        var result = await _service.ImportAsync("thibault", maxGames: 10);

        Assert.Equal(3, _store.Games.Count);
        Assert.Equal(1, _store.Games.Count(g => g.LichessId == "g2"));
        Assert.Equal(1, result.SkippedCount);
    }

    [Fact]
    public async Task ImportAsync_UnknownLichessUser_ThrowsAndSavesNothing()
    {
        _lichess.User = null;

        var exception = await Assert.ThrowsAsync<PlayerNotFoundException>(() => _service.ImportAsync("ghost", null));

        Assert.Contains("n'existe pas sur Lichess", exception.Message);
        Assert.Empty(_store.Players);
        Assert.Equal(0, _store.SaveChangesCount);
    }

    [Fact]
    public async Task ImportAsync_InvalidUsername_ThrowsInvalidRequest()
    {
        await Assert.ThrowsAsync<InvalidRequestException>(() => _service.ImportAsync("not a valid name!", null));
        Assert.Empty(_lichess.Requests);
    }

    [Theory]
    [InlineData(null, GameImportService.DefaultMaxGames)]
    [InlineData(0, 1)]
    [InlineData(10_000, GameImportService.MaxGamesLimit)]
    public async Task ImportAsync_MaxGames_IsClampedToAllowedRange(int? requested, int expected)
    {
        await _service.ImportAsync("thibault", requested);

        Assert.Equal(expected, Assert.Single(_lichess.Requests).Max);
    }
}
