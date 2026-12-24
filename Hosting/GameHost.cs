using Centuriin.CardGame.Core.Extensions.DependencyInjection;
using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;
using Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Centuriin.CardGame.Core.Hosting;

/// <summary>
/// Configures Generic Hosts for authoritative matches and replicas.
/// </summary>
public static class GameHost
{
    /// <summary>
    /// Creates a host builder for authoritative matches.
    /// </summary>
    /// <param name="setup">
    /// Configures the game modules and storage.
    /// </param>
    /// <returns>
    /// The configured host builder.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules or a module declares an invalid set of dependencies.
    /// </exception>
    public static HostApplicationBuilder CreateMasterBuilder(Action<GameMasterOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var builder = CreateHostBuilder();
        builder.Services.AddGameMaster(setup);

        return builder;
    }

    /// <summary>
    /// Creates a host builder for match replicas.
    /// </summary>
    /// <param name="setup">
    /// Configures the local game modules and remote context sources.
    /// </param>
    /// <returns>
    /// The configured host builder.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules or a module declares an invalid set of dependencies.
    /// </exception>
    public static HostApplicationBuilder CreateReplicaBuilder(Action<GameReplicaOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var builder = CreateHostBuilder();
        builder.Services.AddGameReplica(setup);

        return builder;
    }

    /// <summary>
    /// Registers authoritative matches and their startup service in an existing host.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <param name="setup">
    /// Configures the game modules and storage.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules or a module declares an invalid set of dependencies.
    /// </exception>
    public static IServiceCollection AddGameMaster(
        this IServiceCollection services,
        Action<GameMasterOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(setup);

        return services
            .AddCardGameEngine()
            .AddCardGameMasterApplication(setup)
            .AddGameCaches()
            .AddHostedService<StartupHostedService>();
    }

    /// <summary>
    /// Registers match replicas in an existing host.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <param name="setup">
    /// Configures the local game modules and remote context sources.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules or a module declares an invalid set of dependencies.
    /// </exception>
    public static IServiceCollection AddGameReplica(
        this IServiceCollection services,
        Action<GameReplicaOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(setup);

        return services
            .AddCardGameEngine()
            .AddCardGameReplicaApplication(setup)
            .AddGameCaches();
    }

    private static HostApplicationBuilder CreateHostBuilder()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.ConfigureContainer(
            new DefaultServiceProviderFactory(
                new ServiceProviderOptions
                {
                    ValidateOnBuild = true,
                    ValidateScopes = true
                }));

        return builder;
    }

    private static IServiceCollection AddGameCaches(this IServiceCollection services)
    {
        services.TryAddSingleton<IMatchSessionsCache, InMemoryMatchSessionsCache>();
        services.TryAddSingleton<IGameModulesCache, InMemoryGameModulesCache>();

        return services;
    }
}
