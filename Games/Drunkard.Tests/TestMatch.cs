using System.Collections.Immutable;

using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Engine.Models.Profiles;
using Centuriin.CardGame.Core.Extensions.DependencyInjection.Registrations;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal sealed class TestMatch : IDisposable
{
    private const int RECENT_COMMANDS = 3;

    private static readonly GameTypeId s_gameTypeId = new(1);

    private readonly ServiceProvider _services;
    private readonly IServiceScope _scope;
    private readonly IMatch _game;
    private readonly string _scenarioName;
    private IServiceScope? _replayScope;

    public static TestMatchBuilder Builder => new();

    public static EntityId PlayerA { get; } = new(1);

    public static EntityId PlayerB { get; } = new(2);

    public MatchId Id => _game.Id;

    public MatchVersion Version => _game.Version;

    public int CommandsPlayed => Version.Value - Startup.MatchVersion.Value;

    public IReadOnlyMatchState State => _game.State;

    public IMatchEventsBatch Startup { get; }

    private TestMatch(
        ServiceProvider services,
        IServiceScope scope,
        IMatch match,
        string scenarioName)
    {
        _services = services;
        _scope = scope;
        _game = match;
        _scenarioName = scenarioName;

        Startup = ((ExecutedResult)match.Start()).Batch;
    }

    public static EntityId PlayerIdFor(TestPlayer player) =>
        player is TestPlayer.A ? PlayerA : PlayerB;

    public PlayerId GetActorId(EntityId playerId) =>
        State.Entities.Get<Player>(playerId).Get<PlayerIdentifierComponent>().PlayerId;

    public IEngineResult PlayAs(EntityId playerId) => _game.Execute(new PlayCardCommand(Id, GetActorId(playerId)));

    public IMatchEventsBatch PlayNext()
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

    public IReadOnlyList<IMatchEventsBatch> RunUntilFinished(int commandLimit)
    {
        var batches = new List<IMatchEventsBatch>();
        while (State.Status is MatchStatus.Running && batches.Count < commandLimit)
        {
            batches.Add(PlayNext());
        }

        if (State.Status is MatchStatus.Running)
        {
            var recent = batches
                .TakeLast(RECENT_COMMANDS)
                .Select(
                    batch => $"v{batch.MatchVersion.Value}: {string.Join(", ", batch.Events.Select(@event => @event.GetType().Name))}");
            var events = batches.Count == 0 ? "none" : string.Join(" | ", recent);

            throw new InvalidOperationException(
                $"Scenario '{_scenarioName}' is still running after {CommandsPlayed} commands " +
                $"({batches.Count} during this run). Recent events: {events}.");
        }

        return batches;
    }

    public EntityId GetZoneId(EntityId playerId, TestZone zone) => GetZoneId(State, playerId, zone);

    public IEnumerable<Card> GetCards(EntityId playerId, TestZone zone, IReadOnlyMatchState? state = null)
    {
        var gameState = state ?? State;
        var zoneId = GetZoneId(gameState, playerId, zone);

        return gameState.Entities
            .Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == zoneId)
            .OrderBy(card => card.Get<PositionComponent>().Position);
    }

    public async Task<IMatch> StartReplayAsync(CancellationToken token)
    {
        if (_replayScope is not null)
        {
            throw new InvalidOperationException("This test match already has a replica.");
        }

        var scope = _services.CreateScope();
        try
        {
            var services = scope.ServiceProvider;
            var factory = services.GetRequiredService<IMatchFactory>();
            var replica = factory.Create<ReplicaMatch>(Id, s_gameTypeId);
            await LoadAsync(services, replica, token);

            replica.Apply(new BatchesCollection([Startup]));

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

    private static EntityId GetZoneId(IReadOnlyMatchState state, EntityId playerId, TestZone zone)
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
        IMatch match,
        CancellationToken token)
    {
        foreach (var loader in services.GetServices<IMatchLoader>())
        {
            await loader.LoadAsync(match, token);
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
                .AddSingleton<IMatchContextAccessor<
                    MatchGameProfileContextRequest, MatchGameProfileContext>>(
                    new ProfileContextAccessor())
                .AddSingleton<IMatchContextAccessor<
                    MatchSnapshotContextRequest, MatchSnapshotContext>>(
                    new SnapshotContextAccessor(scenario, deck))
                .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
                .AddSingleton<IRandomProvider>(new TestRandomProvider(shuffleOrder))
                .BuildServiceProvider();

            var scope = services.CreateScope();

            try
            {
                var scopedServices = scope.ServiceProvider;
                var matchId = new MatchId(Guid.CreateVersion7());

                var factory = scopedServices.GetRequiredService<IMatchFactory>();
                var match = factory.Create<MasterMatch>(matchId, s_gameTypeId);
                await LoadAsync(scopedServices, match, token);

                return new TestMatch(services, scope, match, scenario?.Name ?? "Fixed deal");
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
        IMatchContextAccessor<MatchGameProfileContextRequest, MatchGameProfileContext>
    {
        private readonly IGameProfile _profile = new GameModule().GameProfile;

        public Task<MatchGameProfileContext> GetContextAsync(
            MatchGameProfileContextRequest request,
            CancellationToken token) =>
            Task.FromResult(new MatchGameProfileContext(request.MatchId, _profile));
    }

    private sealed class SnapshotContextAccessor :
        IMatchContextAccessor<MatchSnapshotContextRequest, MatchSnapshotContext>
    {
        private readonly TestScenario? _scenario;
        private readonly ImmutableArray<TestCard> _deck;
        private readonly PlayerId _playerAId = new(Guid.CreateVersion7());
        private readonly PlayerId _playerBId = new(Guid.CreateVersion7());

        public SnapshotContextAccessor(
            TestScenario? scenario,
            ImmutableArray<TestCard> deck)
        {
            _scenario = scenario;
            _deck = deck;
        }

        public Task<MatchSnapshotContext> GetContextAsync(
            MatchSnapshotContextRequest request,
            CancellationToken token)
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

            var snapshot = new MatchSnapshot(
                request.MatchId,
                s_gameTypeId,
                MatchStatus.Created,
                MatchVersion.Default,
                lastId,
                new TurnOrder([], []),
                entities);

            return Task.FromResult<MatchSnapshotContext>(
                new MatchSnapshotContext(snapshot));
        }
    }
}
