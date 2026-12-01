using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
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
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Loading;
using Centuriin.CardGame.Core.Engine.Loading.Configuration.Pipeline;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Extensions.DependencyInjection;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

internal sealed class GameSessionTestMatch : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly IServiceScope _startupScope;
    private readonly MatchStorage _storage;
    private readonly List<IGameApplicationEvent> _notifications = [];

    private GameDescription Description { get; }

    public IReadOnlyEntitiesCollection Entities => _storage.Entities;

    public IEnumerable<EntityId> Players =>
        Entities.Query<Player>()
            .WithComponent((PlayerIdentifierComponent identifier) => identifier.PlayerId != PlayerId.System)
            .Select(player => player.Id);

    public GameSessionTestMatch(IReadOnlyCollection<CardRank> ranks)
        : this(ranks, TestRandomProvider.Create(), DeckType.Deck36)
    {
    }

    private GameSessionTestMatch(
        IReadOnlyCollection<CardRank> ranks,
        IRandomProvider randomProvider,
        DeckType deckType)
    {
        Description = new(
            new(Guid.NewGuid()),
            new(1),
            new GameSettings(deckType),
            [PlayerId.System, new(Guid.NewGuid()), new(Guid.NewGuid())]);

        var suits = Enum.GetValues<CardSuit>();
        var cards = ranks.Select((rank, index) => new CardTemplate(
            new(index + 1),
            [new RankComponent(rank), new SuitComponent(suits[index % suits.Length])]))
            .ToArray();
        ZoneTemplate[] zones =
        [
            new(new(1), [new ZoneRoleComponent(ZoneRole.Deck)], ZoneScope.Singleton),
            new(new(2), [new ZoneRoleComponent(ZoneRole.Hand)], ZoneScope.PerPlayer),
            new(SlotTemplates.Table, [new ZoneRoleComponent(ZoneRole.Slot)], ZoneScope.PerPlayer),
            new(SlotTemplates.Discard, [new ZoneRoleComponent(ZoneRole.Slot)], ZoneScope.PerPlayer)
        ];

        _storage = new MatchStorage(Description, cards, zones);
        var handler = new NotificationRecorder(_notifications);

        _services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddCardGameCore([new(Description.GameTypeId, new GameModule())])
            .AddSingleton(randomProvider)
            .AddSingleton<IDecksRepository>(_storage)
            .AddSingleton<ITemplatesRepository<ZoneTemplate>>(_storage)
            .AddSingleton<IGameDescriptionRepository>(_storage)
            .AddSingleton<IGameSnapshotsRepository>(_storage)
            .AddSingleton<IApplicationHandler<GameRunningEvent>>(handler)
            .AddSingleton<IApplicationHandler<GameCommandDeclinedEvent>>(handler)
            .AddSingleton<IApplicationHandler<NewGameEventsBatchCreatedEvent>>(handler)
            .BuildServiceProvider();
        _startupScope = _services.CreateScope();
    }

    public static GameSessionTestMatch CreateWithFixedDeal(
        IReadOnlyCollection<CardRank> ranks,
        DeckType deckType = DeckType.Deck36)
    {
        var randomProvider = new Mock<IRandomProvider>(MockBehavior.Strict);
        _ = randomProvider.Setup(provider => provider.Shuffle(It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> ids) => ids.Order());

        return new GameSessionTestMatch(ranks, randomProvider.Object, deckType);
    }

    public Task<IGameSession> StartAsync(CancellationToken token) =>
        _startupScope.ServiceProvider.GetRequiredService<IGameStartupService>()
            .StartupGameAsync(Description, token);

    public async Task<ReplicaGame> CreateReplayAsync(CancellationToken token)
    {
        var services = _startupScope.ServiceProvider;
        var pipeline = services.GetServices<IGameLoader>().OfType<GamePipelineLoader>().Single();
        await pipeline.LoadAsync(Description.GameId, token);

        var state = services.GetRequiredService<IGameState>();
        state.Entities.Add(Entities.Query<Zone>());
        state.Entities.Add(Entities.Query<Card>().Select(card =>
            new Card(card.Id, [card.Get<RankComponent>(), card.Get<SuitComponent>()])));

        var replica = new ReplicaGame(
            Description.GameId,
            state,
            services.GetRequiredService<IGameEventApplier>(),
            services.GetRequiredService<ICommandValidator>());
        _ = replica.Start();

        return replica;
    }

    public TNotification TakeNotification<TNotification>() where TNotification : IGameApplicationEvent
    {
        var notification = _notifications.Should().ContainSingle()
            .Which.Should().BeOfType<TNotification>().Which;
        _notifications.Clear();

        return notification;
    }

    public IGameEventsBatch TakeBatch() => TakeNotification<NewGameEventsBatchCreatedEvent>().Batch;

    public PlayCardCommand PlayAs(EntityId playerId) =>
        new(Description.GameId, Entities.Get<Player>(playerId).Get<PlayerIdentifierComponent>().PlayerId);

    public EntityId GetHand(EntityId playerId) =>
        Entities.Query<Zone>()
            .WithComponent((ZoneRoleComponent x) => x.Role == ZoneRole.Hand)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId)
            .Single().Id;

    public EntityId GetSlot(EntityId playerId, TemplateId templateId) =>
        Entities.Query<Zone>()
            .WithComponent((TemplateComponent x) => x.TemplateId == templateId)
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == playerId)
            .Single().Id;

    public IEnumerable<Card> GetCards(EntityId zoneId) =>
        Entities.Query<Card>()
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == zoneId)
            .OrderBy(card => card.Get<PositionComponent>().Position);

    public void Dispose()
    {
        _startupScope.Dispose();
        _services.Dispose();
    }

    private sealed class MatchStorage :
        IDecksRepository,
        ITemplatesRepository<ZoneTemplate>,
        IGameDescriptionRepository,
        IGameSnapshotsRepository
    {
        private readonly GameDescription _description;
        private readonly IReadOnlyCollection<CardTemplate> _cards;
        private readonly IReadOnlyCollection<ZoneTemplate> _zones;

        private InitialSnapshot? _snapshot;

        public IReadOnlyEntitiesCollection Entities => _snapshot?.Entities
            ?? throw new InvalidOperationException("The match has not stored its initial state.");

        public MatchStorage(
            GameDescription description,
            IReadOnlyCollection<CardTemplate> cards,
            IReadOnlyCollection<ZoneTemplate> zones)
        {
            _description = description;
            _cards = cards;
            _zones = zones;
        }

        public Task<IReadOnlyCollection<CardTemplate>> GetDeckTemplatesAsync(
            GameTypeId gameTypeId,
            PlayerId playerId,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            return Task.FromResult<IReadOnlyCollection<CardTemplate>>(
                gameTypeId == _description.GameTypeId && playerId == PlayerId.System ? _cards : []);
        }

        public Task<IReadOnlyCollection<ZoneTemplate>> GetTemplatesAsync(GameTypeId gameTypeId, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            return Task.FromResult<IReadOnlyCollection<ZoneTemplate>>(
                gameTypeId == _description.GameTypeId ? _zones : []);
        }

        public Task<GameDescription?> FindAsync(GameId gameId, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            return Task.FromResult<GameDescription?>(gameId == _description.GameId ? _description : null);
        }

        public Task AddAsync(GameDescription gameDescription, CancellationToken token) =>
            throw new NotSupportedException();

        public Task AddAsync(
            GameId gameId,
            GameTypeId gameTypeId,
            IReadOnlyInitialStateContext stateContext,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            _snapshot = new InitialSnapshot(gameId, gameTypeId, stateContext.Entities, stateContext.LastEntityId);

            return Task.CompletedTask;
        }

        public Task AddOrUpdateSnapshotAsync(IGame game, CancellationToken token) =>
            throw new NotSupportedException();

        Task<IGameSnapshot?> IGameSnapshotsRepository.FindAsync(GameId gameId, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            return Task.FromResult<IGameSnapshot?>(_snapshot?.GameId == gameId ? _snapshot : null);
        }

        private sealed record InitialSnapshot(
            GameId GameId,
            GameTypeId TypeId,
            IReadOnlyEntitiesCollection Entities,
            EntityId LastEntityId) : IGameSnapshot
        {
            public GameStatus GameStatus => GameStatus.Created;

            public GameVersion Version => GameVersion.Default;
        }
    }

    private sealed class NotificationRecorder : IApplicationHandler<IGameApplicationEvent>
    {
        private readonly List<IGameApplicationEvent> _notifications;

        public NotificationRecorder(List<IGameApplicationEvent> notifications)
        {
            _notifications = notifications;
        }

        public Task HandleAsync(IGameApplicationEvent @event, CancellationToken token)
        {
            _notifications.Add(@event);

            return Task.CompletedTask;
        }
    }
}
