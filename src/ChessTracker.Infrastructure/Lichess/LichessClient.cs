using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Domain;
using ChessTracker.Core.Exceptions;
using Microsoft.Extensions.Logging;

namespace ChessTracker.Infrastructure.Lichess;

/// <summary>
/// Client HTTP typé pour l'API publique Lichess (aucune authentification nécessaire).
/// Les parties sont lues en flux NDJSON : une ligne JSON par partie, traitée au fil de l'eau
/// sans charger toute la réponse en mémoire.
/// </summary>
internal sealed class LichessClient(HttpClient http, ILogger<LichessClient> logger) : ILichessClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<LichessUser?> GetUserAsync(string username, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/user/{Uri.EscapeDataString(username)}");
        using var response = await SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        EnsureSuccess(response);
        var user = await response.Content.ReadFromJsonAsync<LichessUserJson>(JsonOptions, ct);

        // Un compte fermé existe encore dans l'API mais n'a plus de parties exploitables.
        return user is null || user.Disabled == true ? null : new LichessUser(user.Id, user.Username);
    }

    public async IAsyncEnumerable<Game> GetGamesAsync(
        LichessGamesRequest request, [EnumeratorCancellation] CancellationToken ct = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, BuildGamesUri(request));
        httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/x-ndjson"));
        using var response = await SendAsync(httpRequest, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw PlayerNotFoundException.NotOnLichess(request.Username);
        }

        EnsureSuccess(response);

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var json = JsonSerializer.Deserialize<LichessGameJson>(line, JsonOptions);
            var game = json is null ? null : LichessGameMapper.Map(json, request.Username);
            if (game is not null)
            {
                yield return game;
            }
        }
    }

    internal static string BuildGamesUri(LichessGamesRequest request)
    {
        var query = new List<string>
        {
            $"max={request.Max.ToString(CultureInfo.InvariantCulture)}",
            "moves=true",
            "opening=true",
            "finished=true",
            $"sort={(request.OldestFirst ? "dateAsc" : "dateDesc")}",
        };

        if (request.Since is { } since)
        {
            query.Add($"since={ToUnixMilliseconds(since)}");
        }

        if (request.Until is { } until)
        {
            query.Add($"until={ToUnixMilliseconds(until)}");
        }

        return $"api/games/user/{Uri.EscapeDataString(request.Username)}?{string.Join('&', query)}";
    }

    // Les dates lues en base (datetime2) n'ont pas de « Kind » : on précise qu'elles sont en UTC.
    private static long ToUnixMilliseconds(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            return await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new LichessUnavailableException("Impossible de contacter Lichess. Vérifiez la connexion internet.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new LichessUnavailableException("Lichess n'a pas répondu à temps.", ex);
        }
    }

    private void EnsureSuccess(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        logger.LogWarning(
            "Lichess a répondu {StatusCode} pour {Uri}", (int)response.StatusCode, response.RequestMessage?.RequestUri);

        throw response.StatusCode == HttpStatusCode.TooManyRequests
            ? new LichessUnavailableException("Lichess limite le nombre de requêtes : réessayez dans une minute.")
            : new LichessUnavailableException($"Lichess a renvoyé une erreur ({(int)response.StatusCode}).");
    }
}
