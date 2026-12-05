using System.Text.RegularExpressions;
using ChessTracker.Core.Exceptions;

namespace ChessTracker.Core;

/// <summary>
/// Validation et normalisation des pseudos Lichess (lettres, chiffres, « _ » et « - »).
/// </summary>
public static partial class LichessUsername
{
    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]{1,29}$")]
    private static partial Regex Pattern();

    public static bool IsValid(string? username) =>
        username is not null && Pattern().IsMatch(username.Trim());

    /// <summary>Retourne l'identifiant Lichess (minuscules) ou lève une <see cref="InvalidRequestException"/>.</summary>
    public static string Normalize(string? username)
    {
        if (!IsValid(username))
        {
            throw new InvalidRequestException(
                $"Pseudo Lichess invalide : « {username} ». Utilisez 2 à 30 lettres, chiffres, « _ » ou « - ».");
        }

        return username!.Trim().ToLowerInvariant();
    }
}
