using ChessTracker.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ChessTracker.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IGameImportService, GameImportService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IStatsService, StatsService>();

        return services;
    }
}
