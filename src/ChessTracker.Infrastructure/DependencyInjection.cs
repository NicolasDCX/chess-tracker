using ChessTracker.Core.Abstractions;
using ChessTracker.Infrastructure.Lichess;
using ChessTracker.Infrastructure.Persistence;
using ChessTracker.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChessTracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ChessTracker")
            ?? throw new InvalidOperationException("La chaîne de connexion 'ChessTracker' est manquante.");

        services.AddDbContext<ChessTrackerDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ChessTrackerDbContext>());
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IGameRepository, GameRepository>();

        // HttpClient typé géré par IHttpClientFactory (réutilisation des connexions, pas d'épuisement des sockets).
        services.AddHttpClient<ILichessClient, LichessClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Lichess:BaseUrl"] ?? "https://lichess.org/");
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ChessTracker/1.0 (portfolio project)");
        });

        return services;
    }

    /// <summary>Applique les migrations EF Core en attente (utilisé au démarrage en développement).</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessTrackerDbContext>();
        await db.Database.MigrateAsync();
    }
}
