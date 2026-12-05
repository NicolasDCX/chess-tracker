namespace ChessTracker.Core.Domain;

/// <summary>
/// Une partie vue du point de vue du joueur suivi (couleur, résultat, classement).
/// </summary>
public class Game
{
    public int Id { get; set; }

    /// <summary>Identifiant de la partie sur Lichess (8 caractères).</summary>
    public string LichessId { get; set; } = string.Empty;

    public int PlayerId { get; set; }

    public Player? Player { get; set; }

    /// <summary>Date de début de la partie, en UTC.</summary>
    public DateTime PlayedAt { get; set; }

    public bool Rated { get; set; }

    public string Variant { get; set; } = "standard";

    /// <summary>Cadence Lichess : ultraBullet, bullet, blitz, rapid, classical, correspondence.</summary>
    public string Speed { get; set; } = string.Empty;

    public PieceColor PlayerColor { get; set; }

    public GameResult Result { get; set; }

    /// <summary>Fin de partie Lichess : mate, resign, outoftime, draw, stalemate...</summary>
    public string Status { get; set; } = string.Empty;

    public int? PlayerRating { get; set; }

    public int? PlayerRatingDiff { get; set; }

    public string OpponentName { get; set; } = string.Empty;

    public int? OpponentRating { get; set; }

    public string? OpeningEco { get; set; }

    public string? OpeningName { get; set; }

    /// <summary>Famille d'ouverture (partie du nom avant « : »), utilisée pour les statistiques.</summary>
    public string? OpeningFamily { get; set; }

    /// <summary>Nombre de coups complets (un coup = un demi-coup blanc + un demi-coup noir).</summary>
    public int MoveCount { get; set; }

    public int? ClockInitialSeconds { get; set; }

    public int? ClockIncrementSeconds { get; set; }
}
