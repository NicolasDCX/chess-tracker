using ChessTracker.Core.Domain;
using ChessTracker.Core.Exceptions;
using ChessTracker.Core.Models;
using ChessTracker.Core.Services;
using ChessTracker.Tests.Fakes;

namespace ChessTracker.Tests.Core;

public class PlayerServiceTests
{
    private readonly InMemoryChessStore _store = new();
    private readonly PlayerService _service;

    public PlayerServiceTests()
    {
        _service = new PlayerService(_store, _store, _store);
    }

    [Fact]
    public async Task SearchGamesAsync_ReturnsMostRecentFirstWithPaging()
    {
        _store.AddPlayer("thibault", [.. TestGames.OnePerDay(5)]);

        var page = await _service.SearchGamesAsync("Thibault", new GameQuery { Page = 2, PageSize = 2 });

        Assert.Equal(["g3", "g2"], page.Items.Select(g => g.LichessId));
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
    }

    [Fact]
    public async Task SearchGamesAsync_MapsGameToDto()
    {
        var game = TestGames.Create("abcd1234", color: PieceColor.Black);
        game.ClockInitialSeconds = 180;
        game.ClockIncrementSeconds = 2;
        _store.AddPlayer("thibault", game);

        var dto = Assert.Single((await _service.SearchGamesAsync("thibault", new GameQuery())).Items);

        Assert.Equal("https://lichess.org/abcd1234/black", dto.Url);
        Assert.Equal("3+2", dto.TimeControl);
        Assert.Equal(PieceColor.Black, dto.PlayerColor);
    }

    [Fact]
    public async Task DeleteAsync_RemovesPlayerAndGames()
    {
        _store.AddPlayer("thibault", TestGames.Create("g1"));

        await _service.DeleteAsync("thibault");

        Assert.Empty(_store.Players);
        Assert.Empty(_store.Games);
        Assert.Equal(1, _store.SaveChangesCount);
    }

    [Fact]
    public async Task GetAsync_UntrackedPlayer_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<PlayerNotFoundException>(() => _service.GetAsync("nobody"));
        Assert.Contains("n'est pas encore suivi", exception.Message);
    }
}
