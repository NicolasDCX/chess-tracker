namespace ChessTracker.Core.Domain;

/// <summary>
/// Joueur Lichess suivi par l'application.
/// </summary>
public class Player
{
    public int Id { get; set; }

    /// <summary>Identifiant Lichess, toujours en minuscules (clé fonctionnelle unique).</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Pseudo tel qu'affiché sur Lichess (respecte la casse).</summary>
    public string DisplayName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? LastImportedAt { get; set; }

    public List<Game> Games { get; set; } = [];
}
