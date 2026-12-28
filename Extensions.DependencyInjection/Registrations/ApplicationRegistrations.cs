using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

/// <summary>
/// Registers the services used to run card game matches.
/// </summary>
public static partial class ApplicationRegistrations
{
    /// <summary>
    /// Registers application services for authoritative matches.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <param name="setup">
    /// Configures at least one local game module and any additional dependencies.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules, a module declares invalid dependencies, or
    /// <paramref name="setup"/> attempts an invalid handler subscription operation.
    /// </exception>
    public static IServiceCollection AddCardGameMasterApplication(
        this IServiceCollection services,
        Action<GameMasterOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(setup);

        var builder = new GameMasterOptionsBuilder(services);
        builder.ConfigureHandlers(handlers =>
            handlers
                .AddMasterHandlers()
                .AddCommonHandlers());

        setup(builder);

        return builder.Build(isMaster: true).ConfigureAsMaster();
    }

    /// <summary>
    /// Registers application services for match replicas.
    /// </summary>
    /// <param name="services">
    /// The target service collection.
    /// </param>
    /// <param name="setup">
    /// Configures at least one local game module and any additional dependencies.
    /// </param>
    /// <returns>
    /// The configured service collection.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="setup"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The configuration omits game modules, a module declares invalid dependencies, or
    /// <paramref name="setup"/> attempts an invalid handler subscription operation.
    /// </exception>
    public static IServiceCollection AddCardGameReplicaApplication(
        this IServiceCollection services,
        Action<GameReplicaOptionsBuilder> setup)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(setup);

        var builder = new GameReplicaOptionsBuilder(services);
        builder.ConfigureHandlers(handlers =>
            handlers
                .AddCommonHandlers()
                .AddReplicaHandlers());

        setup(builder);

        return builder.Build(isMaster: false).ConfigureAsReplica();
    }

    internal static ApplicationHandlersBuilder AddCommonHandlers(
        this ApplicationHandlersBuilder builder) =>
        builder.Add<MatchEngineFailedEvent, MatchSessionCloseHandler>();

    internal static void AddCardGameApplication(
        this IServiceCollection services,
        IReadOnlyDictionary<GameTypeId, IGameModule> modules,
        bool isMaster)
    {
        if (modules.Count == 0)
        {
            throw new InvalidOperationException("At least one game module must be added.");
        }

        services
            .AddModules(modules, isMaster)
            .AddSingleton(
                typeof(IMatchContextAccessor<,>),
                typeof(ScopedGameContextAccessor<,>))

            .AddSingleton<
                IOwnedMatchSessionFactory, 
                ScopedMatchSessionFactory>()
            .AddKeyedScoped<
                IOwnedMatchSessionFactory, 
                OwnedMatchSessionFactory>(ServiceKeys.SCOPED)

            .AddSingleton<IMatchSessionManager, MatchSessionManager>();
    }

    private static IServiceCollection AddModules(
        this IServiceCollection services,
        IReadOnlyDictionary<GameTypeId, IGameModule> modules,
        bool isMaster)
    {
        foreach (var module in modules.Values)
        {
            var moduleKey = module.Key;
            var dependencies = new ConfigurableModuleDependencies(
                services,
                moduleKey,
                registerMatchDescriptionFactory: isMaster);

            module.Configure(dependencies);

            if (!dependencies.HasMatchDescriptionFactory)
            {
                throw new InvalidOperationException(
                    $"Module '{moduleKey}' must declare a match description factory.");
            }

            if (isMaster)
            {
                module.Configure(new ConfigurableEntityInitializers(services, moduleKey));
            }
        }

        return services
            .AddScoped(typeof(IModulable<>), typeof(ModuleAccessor<>))
            .AddSingleton<IEnumerable<KeyValuePair<GameTypeId, IGameModule>>>(modules);
    }
}
