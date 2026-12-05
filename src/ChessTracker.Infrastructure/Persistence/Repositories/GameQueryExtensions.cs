using ChessTracker.Core.Domain;
using ChessTracker.Core.Models;

namespace ChessTracker.Infrastructure.Persistence.Repositories;

internal static class GameQueryExtensions
{
    /// <summary>
    /// Applique les filtres optionnels de <see cref="GameQuery"/>. Chaque filtre n'est ajouté
    /// que s'il est renseigné, ce qui produit une clause WHERE SQL minimale.
    /// </summary>
    public static IQueryable<Game> ApplyFilters(this IQueryable<Game> games, GameQuery query)
    {
        if (query.Result is { } result)
        {
            games = games.Where(g => g.Result == result);
        }

        if (query.Color is { } color)
        {
            games = games.Where(g => g.PlayerColor == color);
        }

        if (query.Speed is { } speed)
        {
            games = games.Where(g => g.Speed == speed);
        }

        if (query.Opening is { } opening)
        {
            // Traduit en LIKE '%...%' ; la collation par défaut de SQL Server ignore la casse.
            games = games.Where(g => g.OpeningName != null && g.OpeningName.Contains(opening));
        }

        if (query.From is { } from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            games = games.Where(g => g.PlayedAt >= start);
        }

        if (query.To is { } to)
        {
            // Borne exclusive au lendemain : inclut toute la journée « To ».
            var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
            games = games.Where(g => g.PlayedAt < end);
        }

        return games;
    }
}
