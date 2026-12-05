using ChessTracker.Core.Dtos;
using ChessTracker.Core.Models;
using ChessTracker.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChessTracker.Api.Controllers;

/// <summary>
/// Joueurs suivis, import de leurs parties Lichess, consultation et statistiques.
/// Le contrôleur reste fin : il traduit HTTP ↔ services, la logique métier est dans ChessTracker.Core.
/// </summary>
[ApiController]
[Route("api/players")]
[Produces("application/json")]
public sealed class PlayersController(
    IPlayerService players,
    IGameImportService importer,
    IStatsService stats) : ControllerBase
{
    /// <summary>Liste des joueurs suivis avec leur nombre de parties.</summary>
    [HttpGet]
    public Task<IReadOnlyList<PlayerSummaryDto>> GetAll(CancellationToken ct) =>
        players.GetAllAsync(ct);

    /// <summary>Résumé d'un joueur suivi.</summary>
    [HttpGet("{username}")]
    [ProducesResponseType<PlayerSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PlayerSummaryDto> Get(string username, CancellationToken ct) =>
        players.GetAsync(username, ct);

    /// <summary>
    /// Importe les parties du joueur depuis Lichess (crée le joueur au premier import).
    /// Chaque appel récupère au plus <paramref name="max"/> parties (100 par défaut, 500 maximum).
    /// </summary>
    [HttpPost("{username}/import")]
    [ProducesResponseType<ImportResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public Task<ImportResultDto> Import(string username, [FromQuery] int? max, CancellationToken ct) =>
        importer.ImportAsync(username, max, ct);

    /// <summary>Parties du joueur, filtrées et paginées (les plus récentes d'abord).</summary>
    [HttpGet("{username}/games")]
    [ProducesResponseType<PagedResult<GameDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PagedResult<GameDto>> GetGames(string username, [FromQuery] GameQuery query, CancellationToken ct) =>
        players.SearchGamesAsync(username, query, ct);

    /// <summary>Statistiques du joueur, éventuellement limitées à une cadence (bullet, blitz, rapid...).</summary>
    [HttpGet("{username}/stats")]
    [ProducesResponseType<PlayerStatsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PlayerStatsDto> GetStats(string username, [FromQuery] string? speed, CancellationToken ct) =>
        stats.GetStatsAsync(username, speed, ct);

    /// <summary>Arrête de suivre le joueur et supprime ses parties.</summary>
    [HttpDelete("{username}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string username, CancellationToken ct)
    {
        await players.DeleteAsync(username, ct);
        return NoContent();
    }
}
