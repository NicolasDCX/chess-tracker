namespace ChessTracker.Core.Exceptions;

/// <summary>
/// Erreur métier attendue. L'API la traduit en réponse HTTP (ProblemDetails) ;
/// les messages sont destinés à être affichés à l'utilisateur.
/// </summary>
public abstract class ChessTrackerException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>Le joueur n'existe pas sur Lichess, ou n'est pas encore suivi par l'application.</summary>
public sealed class PlayerNotFoundException(string username, string message)
    : ChessTrackerException(message)
{
    public string Username { get; } = username;

    public static PlayerNotFoundException NotOnLichess(string username) =>
        new(username, $"Le joueur « {username} » n'existe pas sur Lichess.");

    public static PlayerNotFoundException NotTracked(string username) =>
        new(username, $"Le joueur « {username} » n'est pas encore suivi. Importez ses parties d'abord.");
}

/// <summary>Paramètres de requête invalides (pseudo mal formé, plage de dates incohérente...).</summary>
public sealed class InvalidRequestException(string message) : ChessTrackerException(message);

/// <summary>Lichess ne répond pas, renvoie une erreur ou limite le débit (HTTP 429).</summary>
public sealed class LichessUnavailableException(string message, Exception? innerException = null)
    : ChessTrackerException(message, innerException);
