using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;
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
    /// The target service collection.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection UseInMemoryStorage(this IServiceCollection services) =>
        services
            .AddSingleton<ITemplatesRepository, TemplatesRepository>()
            .AddSingleton<IDecksRepository, DecksRepository>()
            .AddSingleton<IMatchDescriptionRepository, MatchDescriptionRepository>()
            .AddSingleton<IMatchSnapshotsRepository, MatchSnapshotsRepository>()
            .AddSingleton<IMatchEventsRepository, MatchEventsRepository>()
            .AddSingleton<IMatchesRepository, MatchesRepository>()

            .AddSingleton<IMatchSessionsCache, InMemoryMatchSessionsCache>()
            .AddSingleton<IGameModulesCache, InMemoryGameModulesCache>();
}
