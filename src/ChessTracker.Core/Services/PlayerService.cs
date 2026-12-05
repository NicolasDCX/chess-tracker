using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;
using ChessTracker.Core.Exceptions;
using ChessTracker.Core.Models;

namespace ChessTracker.Core.Services;

public interface IPlayerService
{
    Task<IReadOnlyList<PlayerSummaryDto>> GetAllAsync(CancellationToken ct = default);

    Task<PlayerSummaryDto> GetAsync(string username, CancellationToken ct = default);

    Task<PagedResult<GameDto>> SearchGamesAsync(string username, GameQuery query, CancellationToken ct = default);

    Task DeleteAsync(string username, CancellationToken ct = default);
}

public sealed class PlayerService(IPlayerRepository players, IGameRepository games, IUnitOfWork unitOfWork)
    : IPlayerService
{
    public Task<IReadOnlyList<PlayerSummaryDto>> GetAllAsync(CancellationToken ct = default) =>
        players.GetSummariesAsync(ct);

    public async Task<PlayerSummaryDto> GetAsync(string username, CancellationToken ct = default)
    {
        var lichessId = LichessUsername.Normalize(username);
        return await players.GetSummaryAsync(lichessId, ct) ?? throw PlayerNotFoundException.NotTracked(lichessId);
    }

    public async Task<PagedResult<GameDto>> SearchGamesAsync(string username, GameQuery query, CancellationToken ct = default)
    {
        var player = await GetTrackedPlayerAsync(username, ct);
        var page = await games.SearchAsync(player.Id, query.Normalize(), ct);
        return page.Map(game => game.ToDto());
    }

    public async Task DeleteAsync(string username, CancellationToken ct = default)
    {
        var player = await GetTrackedPlayerAsync(username, ct);
        players.Remove(player); // Les parties sont supprimées en cascade (clé étrangère ON DELETE CASCADE).
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Player> GetTrackedPlayerAsync(string username, CancellationToken ct)
    {
        var lichessId = LichessUsername.Normalize(username);
        return await players.GetByUsernameAsync(lichessId, ct) ?? throw PlayerNotFoundException.NotTracked(lichessId);
    }
}
