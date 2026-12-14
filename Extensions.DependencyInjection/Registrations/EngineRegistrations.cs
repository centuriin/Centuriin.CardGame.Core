using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Commands.Rules;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Factories;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Systems;
using Centuriin.CardGame.Core.Engine.ECS.Templates;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Loading;
using Centuriin.CardGame.Core.Engine.Loading.Configuration.Commands;
using Centuriin.CardGame.Core.Engine.Loading.Configuration.Pipeline;
using Centuriin.CardGame.Core.Engine.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

/// <summary>
/// Registers the card game engine and its match-scoped dependencies.
/// </summary>
public static class EngineRegistrations
{
    /// <summary>
    /// Registers the engine loop, loaders, and match-scoped factories.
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
    /// <remarks>
    /// The host supplies logging and accessors for profiles and snapshots.
    /// </remarks>
    public static IServiceCollection AddCardGameEngine(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services
            .AddSingleton(typeof(ICoreLogger<>), typeof(CoreLoggerAdapter<>))
            .AddSingleton<IRandomProvider, DefaultRandomProvider>()
            .AddLoading()
            .AddGameLoop()
            .AddFactories();
    }

    private static IServiceCollection AddLoading(this IServiceCollection services) =>
        services
            .AddScoped<IMatchLoader, GamePipelineLoader>()
            .AddScoped<IMatchLoader, GameCommandValidatorLoader>()
            .AddScoped<IMatchLoader, MatchSnapshotLoader>();

    private static IServiceCollection AddGameLoop(this IServiceCollection services) =>
        services
            .AddScoped<IMatchEventBus, MatchEventBus>()
            .AddScoped<IMatchEventBusReader>(sp =>
                sp.GetRequiredService<IMatchEventBus>())
            .AddScoped<IMatchEventBusWriter>(sp =>
                sp.GetRequiredService<IMatchEventBus>())

            .AddScoped<ICommandValidator, CommandValidator>()

            .AddScoped<MatchEventCoordinator>()
            .AddScoped<IMatchEventApplier>(sp =>
                sp.GetRequiredService<MatchEventCoordinator>())
            .AddScoped<IMatchEventProducer>(sp =>
                sp.GetRequiredService<MatchEventCoordinator>())

            .AddScoped<MatchEventDispatcher>()
            .AddScoped<IConsumingSubscriberDispatcher>(sp =>
                sp.GetRequiredService<MatchEventDispatcher>())
            .AddScoped<IProducingSubscriberDispatcher>(sp =>
                sp.GetRequiredService<MatchEventDispatcher>())

            .AddScoped<MatchState>()
            .AddScoped<IMatchState, MatchState>(sp =>
                sp.GetRequiredService<MatchState>())
            .AddScoped<IReadOnlyMatchState>(sp =>
                sp.GetRequiredService<MatchState>())

            .AddScoped<ITurnAutomat, TurnAutomat>();

    private static IServiceCollection AddFactories(this IServiceCollection services) =>
        services
            .AddScoped<IEntityIdProvider, EntityIdProvider>()
            .AddScoped<IEntityFactory<Zone, ZoneTemplate>, ZoneFactory>()
            .AddScoped<IEntityFactory<Card, CardTemplate>, CardFactory>()
            .AddScoped<IEntityFactory<Player, PlayerTemplate>, PlayerFactory>()

            .AddScoped<ISystemFactory, SystemFactory>()
            .AddScoped<ICommandRuleFactory, RuleFactory>()
            .AddScoped<IMatchFactory, GameFactory>();

}
