using ChessTracker.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ChessTracker.Api.Errors;

/// <summary>
/// Traduit les exceptions métier en réponses HTTP au format ProblemDetails (RFC 9457).
/// Les autres exceptions ne sont pas gérées ici : elles donnent une erreur 500 générique,
/// sans détail technique exposé au client.
/// </summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            PlayerNotFoundException => (StatusCodes.Status404NotFound, "Joueur introuvable"),
            InvalidRequestException => (StatusCodes.Status400BadRequest, "Requête invalide"),
            LichessUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Lichess indisponible"),
            _ => (0, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        logger.LogInformation("Erreur métier {Status} : {Message}", status, exception.Message);
        httpContext.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = exception.Message },
        });
    }
}
