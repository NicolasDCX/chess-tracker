using ChessTracker.Core.Domain;
using ChessTracker.Core.Exceptions;

namespace ChessTracker.Core.Models;

/// <summary>
/// Filtres et pagination de la liste des parties (lus depuis la query string).
/// </summary>
public sealed class GameQuery
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public GameResult? Result { get; set; }

    public PieceColor? Color { get; set; }

    public string? Speed { get; set; }

    /// <summary>Recherche partielle dans le nom de l'ouverture.</summary>
    public string? Opening { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>
    /// Retourne une copie nettoyée : textes vides ignorés, page et taille de page bornées.
    /// </summary>
    public GameQuery Normalize()
    {
        if (From is { } from && To is { } to && from > to)
        {
            throw new InvalidRequestException("La date de début doit être antérieure ou égale à la date de fin.");
        }

        return new GameQuery
        {
            Result = Result,
            Color = Color,
            Speed = string.IsNullOrWhiteSpace(Speed) ? null : Speed.Trim(),
            Opening = string.IsNullOrWhiteSpace(Opening) ? null : Opening.Trim(),
            From = From,
            To = To,
            Page = Math.Max(1, Page),
            PageSize = Math.Clamp(PageSize, 1, MaxPageSize),
        };
    }
}
