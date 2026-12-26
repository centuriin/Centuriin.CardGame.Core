using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Logic.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Logic.Profiles.Commands;
using Centuriin.CardGame.Core.Engine.Logic.Profiles.Pipeline;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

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
    /// The host supplies logging. Match loaders run in registration order, configuring
    /// systems and command validation rules before loading the snapshot.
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
