using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

/// <summary>
/// Registers the in-memory storage services.
/// </summary>
public static class Registration
{
    /// <summary>
    /// Registers the in-memory repositories.
    /// </summary>
    /// <param name="services">
    /// The service collection to configure.
    /// </param>
    /// <returns>
    /// The service collection for further configuration.
    /// </returns>
    public static IServiceCollection UseInMemoryStorage(this IServiceCollection services) =>
        services
            .AddSingleton<ITemplatesRepository, TemplatesRepository>()
            .AddSingleton<IDecksRepository, DecksRepository>()
            .AddSingleton<IMatchDescriptionRepository, MatchDescriptionRepository>()
            .AddSingleton<IMatchSnapshotsRepository, MatchSnapshotsRepository>()
            .AddSingleton<IMatchEventsRepository, MatchEventsRepository>()
            .AddSingleton<IMatchRepository, MatchRepository>();
}
