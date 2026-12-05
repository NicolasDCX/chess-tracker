using ChessTracker.Core.Domain;

namespace ChessTracker.Core.Models;

// Modèles de lecture renvoyés par les requêtes d'agrégation du repository.

/// <summary>Plus ancienne et plus récente partie stockées pour un joueur.</summary>
public sealed record GameDateRange(DateTime Earliest, DateTime Latest);

/// <summary>Nombre de parties pour une combinaison couleur / cadence / résultat.</summary>
public sealed record ResultCountRow(PieceColor Color, string Speed, GameResult Result, int Count);

/// <summary>Ligne renvoyée par la requête SQL des ouvertures les plus jouées.</summary>
public sealed class OpeningStatsRow
{
    public string Family { get; init; } = string.Empty;

    public int Games { get; init; }

    public int Wins { get; init; }

    public int Draws { get; init; }

    public int Losses { get; init; }
}

/// <summary>Ligne renvoyée par la requête SQL de l'historique de classement (un point par jour).</summary>
public sealed class RatingPointRow
{
    public DateOnly Day { get; init; }

    public int Rating { get; init; }
}
