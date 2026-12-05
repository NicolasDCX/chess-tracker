using ChessTracker.Core.Domain;
using ChessTracker.Core.Dtos;
using ChessTracker.Core.Models;

namespace ChessTracker.Core.Services;

/// <summary>
/// Calculs statistiques purs (sans accès aux données), faciles à tester unitairement.
/// </summary>
public static class StatsCalculator
{
    /// <summary>
    /// Victoires / nulles / défaites + taux de victoire et score (victoire = 1 point, nulle = ½),
    /// en pourcentage arrondi à une décimale.
    /// </summary>
    public static ResultBreakdownDto Breakdown(int wins, int draws, int losses)
    {
        var games = wins + draws + losses;
        return new ResultBreakdownDto(
            games, wins, draws, losses, Percent(wins, games), Percent(wins + draws / 2.0, games));
    }

    public static ResultBreakdownDto Breakdown(IEnumerable<ResultCountRow> rows)
    {
        int wins = 0, draws = 0, losses = 0;
        foreach (var row in rows)
        {
            switch (row.Result)
            {
                case GameResult.Win: wins += row.Count; break;
                case GameResult.Draw: draws += row.Count; break;
                case GameResult.Loss: losses += row.Count; break;
            }
        }

        return Breakdown(wins, draws, losses);
    }

    /// <summary>Regroupe les compteurs selon une clé (couleur, cadence...), du groupe le plus joué au moins joué.</summary>
    public static IReadOnlyList<GroupStatsDto> GroupBy(IEnumerable<ResultCountRow> rows, Func<ResultCountRow, string> keySelector) =>
        rows.GroupBy(keySelector)
            .Select(group => new GroupStatsDto(group.Key, Breakdown(group)))
            .OrderByDescending(group => group.Results.Games)
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .ToList();

    private static double Percent(double value, int total) =>
        total == 0 ? 0 : Math.Round(100 * value / total, 1, MidpointRounding.AwayFromZero);
}
