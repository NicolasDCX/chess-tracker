using System.Net;
using System.Text;
using ChessTracker.Core.Abstractions;
using ChessTracker.Core.Exceptions;
using ChessTracker.Infrastructure.Lichess;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChessTracker.Tests.Infrastructure;

public class LichessClientTests
{
    private const string GameTemplate =
        """{"id":"ID","rated":true,"speed":"blitz","createdAt":1796477165557,"status":"STATUS","players":{"white":{"user":{"name":"Thibault","id":"thibault"},"rating":1700},"black":{"user":{"name":"bob","id":"bob"},"rating":1650}},"winner":"white"}""";

    private static string GameLine(string id, string status = "mate") =>
        GameTemplate.Replace("ID", id).Replace("STATUS", status);

    [Fact]
    public async Task GetGamesAsync_ReadsNdjsonStreamLineByLine()
    {
        var body = string.Join('\n', GameLine("game0001"), "", GameLine("aborted1", "aborted"), GameLine("game0002"));
        var (client, handler) = CreateClient(HttpStatusCode.OK, body);

        var games = new List<string>();
        await foreach (var game in client.GetGamesAsync(new LichessGamesRequest("thibault", 10)))
        {
            games.Add(game.LichessId);
        }

        Assert.Equal(["game0001", "game0002"], games);
        Assert.Equal("application/x-ndjson", handler.LastRequest!.Headers.Accept.Single().MediaType);
    }

    [Fact]
    public async Task GetGamesAsync_UnknownPlayer_ThrowsPlayerNotFound()
    {
        var (client, _) = CreateClient(HttpStatusCode.NotFound);

        await Assert.ThrowsAsync<PlayerNotFoundException>(async () =>
        {
            await foreach (var _ in client.GetGamesAsync(new LichessGamesRequest("ghost", 10)))
            {
            }
        });
    }

    [Fact]
    public async Task GetGamesAsync_RateLimited_ThrowsLichessUnavailable()
    {
        var (client, _) = CreateClient(HttpStatusCode.TooManyRequests);

        var exception = await Assert.ThrowsAsync<LichessUnavailableException>(async () =>
        {
            await foreach (var _ in client.GetGamesAsync(new LichessGamesRequest("thibault", 10)))
            {
            }
        });

        Assert.Contains("réessayez", exception.Message);
    }

    [Fact]
    public async Task GetUserAsync_ReturnsIdAndDisplayName()
    {
        var (client, handler) = CreateClient(HttpStatusCode.OK, """{"id":"thibault","username":"Thibault"}""");

        var user = await client.GetUserAsync("thibault");

        Assert.Equal(new LichessUser("thibault", "Thibault"), user);
        Assert.Equal("/api/user/thibault", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "{}")]
    [InlineData(HttpStatusCode.OK, """{"id":"closed","username":"Closed","disabled":true}""")]
    public async Task GetUserAsync_UnknownOrClosedAccount_ReturnsNull(HttpStatusCode status, string body)
    {
        var (client, _) = CreateClient(status, body);

        Assert.Null(await client.GetUserAsync("closed"));
    }

    [Fact]
    public void BuildGamesUri_IncludesFiltersAsUnixMilliseconds()
    {
        var request = new LichessGamesRequest("thibault", 50)
        {
            Since = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            OldestFirst = true,
        };

        var uri = LichessClient.BuildGamesUri(request);

        Assert.StartsWith("api/games/user/thibault?", uri);
        Assert.Contains("max=50", uri);
        Assert.Contains("sort=dateAsc", uri);
        Assert.Contains("since=1767225600000", uri);
        Assert.DoesNotContain("until=", uri);
    }

    private static (LichessClient Client, StubHandler Handler) CreateClient(HttpStatusCode status, string body = "")
    {
        var handler = new StubHandler(status, body);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://lichess.test/") };
        return (new LichessClient(http, NullLogger<LichessClient>.Instance), handler);
    }

    /// <summary>Remplace le réseau : renvoie toujours la même réponse et mémorise la requête.</summary>
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/x-ndjson"),
                RequestMessage = request,
            });
        }
    }
}
