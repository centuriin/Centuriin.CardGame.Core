using System.Collections.Immutable;

using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Templates;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Loading;
using Centuriin.CardGame.Core.Engine.Loading.Configuration;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Extensions.DependencyInjection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal sealed class TestMatch : IDisposable
{
    private const int RECENT_COMMANDS = 3;

    private readonly ServiceProvider _services;
    private readonly IServiceScope _scope;
    private readonly IGame _game;
    private readonly string _scenarioName;
    private IServiceScope? _replayScope;

    public static TestMatchBuilder Builder => new();

    public static EntityId PlayerA { get; } = new(1);

    public static EntityId PlayerB { get; } = new(2);

    public GameId Id => _game.Id;

    public GameVersion Version => _game.Version;

    public int CommandsPlayed => Version.Value - Startup.GameVersion.Value;

    public IReadOnlyGameState State => _game.State;

    public IGameEventsBatch Startup { get; }

    private TestMatch(
        ServiceProvider services,
        IServiceScope scope,
        IGame game,
        string scenarioName)
    {
        _services = services;
        _scope = scope;
        _game = game;
        _scenarioName = scenarioName;

        Startup = ((ExecutedResult)game.Start()).Batch;
    }

    public static EntityId PlayerIdFor(TestPlayer player) =>
        player is TestPlayer.A ? PlayerA : PlayerB;

    public PlayerId GetActorId(EntityId playerId) =>
        State.Entities.Get<Player>(playerId).Get<PlayerIdentifierComponent>().PlayerId;

    public IEngineResult PlayAs(EntityId playerId) => _game.Execute(new PlayCardCommand(Id, GetActorId(playerId)));

    public IGameEventsBatch PlayNext()
    {
        var activePlayer = State.TurnAutomat.ActivePlayer;
        var result = PlayAs(activePlayer);

        if (result is not ExecutedResult executed)
        {
            throw new InvalidOperationException(
                $"Scenario '{_scenarioName}' could not play as player {activePlayer.Value} " +
                $"at version {Version.Value}: {result.GetType().Name}.");
        }

        return executed.Batch;
    }

    public IReadOnlyList<IGameEventsBatch> RunUntilFinished(int commandLimit)
    {
        var batches = new List<IGameEventsBatch>();
        while (State.Status is GameStatus.Running && batches.Count < commandLimit)
        {
            batches.Add(PlayNext());
        }

        if (State.Status is GameStatus.Running)
        {
            var recent = batches
                .TakeLast(RECENT_COMMANDS)
                .Select(
                    batch => $"v{batch.GameVersion.Value}: {string.Join(", ", batch.Events.Select(@event => @event.GetType().Name))}");
            var events = batches.Count == 0 ? "none" : string.Join(" | ", recent);

            throw new InvalidOperationException(
                $"Scenario '{_scenarioName}' is still running after {CommandsPlayed} commands " +
                $"({batches.Count} during this run). Recent events: {events}.");
        }

        return batches;
    }

    public EntityId GetZoneId(EntityId playerId, TestZone zone) => GetZoneId(State, playerId, zone);

    public IEnumerable<Card> GetCards(EntityId playerId, TestZone zone, IReadOnlyGameState? state = null)
    {
        var gameState = state ?? State;
        var zoneId = GetZoneId(gameState, playerId, zone);

        return gameState.Entities
            .Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == zoneId)
            .OrderBy(card => card.Get<PositionComponent>().Position);
    }

    public async Task<ReplicaGame> StartReplayAsync(CancellationToken token)
    {
        if (_replayScope is not null)
        {
            throw new InvalidOperationException("This test match already has a replica.");
        }

        var scope = _services.CreateScope();
        try
        {
            var services = scope.ServiceProvider;
            await LoadAsync(services, Id, token);

            var replica = ActivatorUtilities.CreateInstance<ReplicaGame>(services, Id);
            _ = replica.Start();
            replica.Apply(Startup);

            _replayScope = scope;

            return replica;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        _replayScope?.Dispose();
        _scope.Dispose();
        _services.Dispose();
    }

    private static EntityId GetZoneId(IReadOnlyGameState state, EntityId playerId, TestZone zone)
    {
        var zones = state.Entities
            .Query<Zone>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId);

        if (zone is TestZone.Hand)
        {
            return zones.WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand).Single().Id;
        }

        var templateId = zone is TestZone.Table ? SlotTemplates.Table : SlotTemplates.Discard;
        return zones.WithComponent((TemplateComponent x) => x.TemplateId == templateId).Single().Id;
    }

    private static async Task LoadAsync(
        IServiceProvider services,
        GameId gameId,
        CancellationToken token)
    {
        foreach (var loader in services.GetServices<IGameLoader>())
        {
            await loader.LoadAsync(gameId, token);
        }
    }

    public sealed class TestMatchBuilder
    {
        private TestScenario? _scenario;
        private ImmutableArray<TestCard> _deck;

        public TestMatchBuilder WithScenario(TestScenario scenario)
        {
            _scenario = scenario;

            return this;
        }

        public TestMatchBuilder WithDeck(ImmutableArray<TestCard> cards)
        {
            _deck = cards;

            return this;
        }

        public async Task<TestMatch> BuildAsync(CancellationToken token)
        {
            if (_scenario is null && _deck.IsDefault)
            {
                throw new InvalidOperationException("Set a scenario or a fixed deck before building a test match.");
            }

            var scenario = _scenario;
            var deck = _deck.IsDefault ? [] : _deck;

            var first = PlayerIdFor(scenario?.FirstPlayer ?? TestPlayer.A);
            var second = first == PlayerA ? PlayerB : PlayerA;
            var shuffleOrder = new[] { first, second }.Concat(deck.Select(card => card.Id));

            var services = new ServiceCollection()
                .AddCardGameEngine()
                .AddSingleton<IGameContextAccessor<IGameProfileContext>>(
                    new ProfileContextAccessor())
                .AddSingleton<IGameContextAccessor<IReadOnlyInitialStateContext>>(
                    new InitialStateAccessor(scenario, deck))
                .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
                .AddSingleton<IRandomProvider>(new TestRandomProvider(shuffleOrder))
                .BuildServiceProvider();

            var scope = services.CreateScope();

            try
            {
                var scopedServices = scope.ServiceProvider;
                var gameId = new GameId(Guid.CreateVersion7());

                await LoadAsync(scopedServices, gameId, token);

                var game = scopedServices.GetRequiredService<IGameFactory>().CreateMaster(gameId);

                return new TestMatch(services, scope, game, scenario?.Name ?? "Fixed deal");
            }
            catch
            {
                scope?.Dispose();
                services.Dispose();
                throw;
            }
        }
    }

    private sealed class ProfileContextAccessor :
        IGameContextAccessor<IGameProfileContext>
    {
        private readonly IGameProfile _profile = new GameModule().GameProfile;

        public Task<IGameProfileContext> GetContextAsync(GameId gameId, CancellationToken token) =>
            Task.FromResult<IGameProfileContext>(new ProfileContext(gameId, _profile));

        private sealed record ProfileContext(GameId GameId, IGameProfile Profile) :
            IGameProfileContext;
    }

    private sealed class InitialStateAccessor :
        IGameContextAccessor<IReadOnlyInitialStateContext>
    {
        private readonly TestScenario? _scenario;
        private readonly ImmutableArray<TestCard> _deck;
        private readonly PlayerId _playerAId = new(Guid.CreateVersion7());
        private readonly PlayerId _playerBId = new(Guid.CreateVersion7());

        public InitialStateAccessor(TestScenario? scenario, ImmutableArray<TestCard> deck)
        {
            _scenario = scenario;
            _deck = deck;
        }

        public Task<IReadOnlyInitialStateContext> GetContextAsync(GameId gameId, CancellationToken token)
        {
            var entities = new TestGameStateBuilder()
                .WithPlayer(EntityId.Default, PlayerRole.Bank, PlayerId.System)
                .WithPlayer(PlayerA, PlayerRole.Participant, _playerAId)
                .WithPlayer(PlayerB, PlayerRole.Participant, _playerBId)
                .WithHand(new(3), PlayerA, _scenario?.HandA ?? [])
                .WithHand(new(4), PlayerB, _scenario?.HandB ?? [])
                .WithSlot(new(5), PlayerA, SlotTemplates.Table)
                .WithSlot(new(6), PlayerB, SlotTemplates.Table)
                .WithSlot(new(7), PlayerA, SlotTemplates.Discard)
                .WithSlot(new(8), PlayerB, SlotTemplates.Discard)
                .WithDeck(new(9), _deck)
                .BuildEntities();

            var lastId = entities.Max(entity => entity.Id);

            return Task.FromResult<IReadOnlyInitialStateContext>(new InitialStateContext(gameId, lastId, entities));
        }

        private sealed record InitialStateContext(
            GameId GameId,
            EntityId LastEntityId,
            IReadOnlyEntitiesCollection Entities) : IReadOnlyInitialStateContext;
    }
}
