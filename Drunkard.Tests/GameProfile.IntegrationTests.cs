using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Systems;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Loading.Configuration.Pipeline;
using Centuriin.CardGame.Core.Engine.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Extensions.DependencyInjection;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class GameProfileIntegrationTests : IDisposable
{
    private readonly EntityId _first = new(81);
    private readonly EntityId _second = new(73);
    private readonly EntityId _firstHand = new(29);
    private readonly EntityId _secondHand = new(45);
    private readonly EntityId _firstTable = new(61);
    private readonly EntityId _secondTable = new(12);
    private readonly EntityId _firstDiscard = new(337);
    private readonly EntityId _secondDiscard = new(101);

    private readonly ServiceProvider _services = new ServiceCollection()
        .AddCardGameCore([])
        .BuildServiceProvider();

    private GameEventDispatcher? _dispatcher;

    [Fact(DisplayName = "Can deal the shared deck and announce turns through the game profile.")]
    [Trait("Category", "Integration")]
    public async Task CanDealAndAnnounceTurnsAsync()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var bank = new EntityId(69);
        var deck = new Zone(new(40), [new ZoneRoleComponent(ZoneRole.Deck), new OwnerComponent(bank)]);
        var deckZone = new ZoneComponent(deck.Id);
        var cards = Enumerable.Range(100, 36)
            .Select(id => new Card(new(id), [deckZone]));

        var state = CreatePlayerLayout()
            .WithPlayer(bank, PlayerRole.Bank)
            .WithZone(deck)
            .WithCards(cards)
            .Build();
        state.ChangeStatus(GameStatus.Running);

        using var scope = _services.CreateScope();
        var systemFactory = scope.ServiceProvider.GetRequiredService<ISystemFactory>();

        var coordinator = await CreateCoordinatorAsync(
            gameId,
            state,
            systemFactory,
            TestContext.Current.CancellationToken);

        // Act
        var startup = coordinator.Produce(new GameStartedEvent(gameId));
        var firstPlayer = state.TurnAutomat.ActivePlayer;
        var nextTurn = coordinator.Produce(new TurnEndedEvent(gameId, firstPlayer));
        var activePlayer = state.TurnAutomat.ActivePlayer;

        // Assert
        startup.Should().HaveCount(39);
        startup.Should().OnlyContain(@event => @event.GameId == gameId);
        startup.OfType<GameStartedEvent>().Should().ContainSingle();
        startup.OfType<TurnStartedEvent>().Should().ContainSingle().Which.PlayerId.Should().Be(firstPlayer);

        var deals = startup.OfType<OrderedCardDealtEvent>().ToList();
        deals.Should().HaveCount(36);

        var dealtCards = state.Entities.Query<Card>().ToList();
        dealtCards.Should().HaveCount(36);
        dealtCards.Should().NotContain(card => card.Get<ZoneComponent>().CurrentZoneId == deck.Id);
        dealtCards.Should().NotContain(card => card.Get<OwnerComponent>().CurrentOwnerId == bank);

        (EntityId Hand, EntityId Owner)[] hands = [(_firstHand, _first), (_secondHand, _second)];
        foreach (var (hand, owner) in hands)
        {
            var handCards = dealtCards
                .Where(card => card.Get<ZoneComponent>().CurrentZoneId == hand)
                .OrderBy(card => card.Get<PositionComponent>().Position)
                .ToList();

            handCards.Should().HaveCount(18);
            handCards.Should().OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == owner);
            handCards.Select(card => card.Get<PositionComponent>().Position).Should().Equal(Enumerable.Range(0, 18));
            handCards.Select(card => card.Id)
                .Should().Equal(deals.Where(deal => deal.NewZoneId == hand).Select(deal => deal.CardId));
        }

        nextTurn.Should().HaveCount(2);
        nextTurn.OfType<TurnStartedEvent>().Should().ContainSingle().Which.PlayerId.Should().Be(activePlayer);
        nextTurn.OfType<CardPlayedEvent>().Should().BeEmpty();
        activePlayer.Should().NotBe(firstPlayer);
    }

    [Fact(DisplayName = "Can refill, finish the final battle, and keep every card through the game profile.")]
    [Trait("Category", "Integration")]
    public async Task CanFinishMultipleBattlesAsync()
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var ace = new EntityId(203);
        var three = new EntityId(141);
        var king = new EntityId(321);
        var two = new EntityId(112);

        var state = CreatePlayerLayout()
            .WithSlot(_secondTable, _second, SlotTemplates.Table)
            .WithSlot(_firstTable, _first, SlotTemplates.Table)
            .WithSlot(_firstDiscard, _first, SlotTemplates.Discard)
            .WithSlot(_secondDiscard, _second, SlotTemplates.Discard)
            .WithCard(ace, _firstHand, position: 0, rank: CardRank.Ace)
            .WithCard(two, _secondHand, position: 2, rank: CardRank.Two)
            .WithCard(king, _secondHand, position: 1, rank: CardRank.King)
            .WithCard(three, _secondHand, position: 0, rank: CardRank.Three)
            .Build();
        state.ChangeStatus(GameStatus.Running);

        using var scope = _services.CreateScope();
        var systemFactory = scope.ServiceProvider.GetRequiredService<ISystemFactory>();

        var coordinator = await CreateCoordinatorAsync(
            gameId,
            state,
            systemFactory,
            TestContext.Current.CancellationToken);

        // Act
        _ = coordinator.Produce(new PlayCardEvent(gameId, _first));
        var firstBattle = coordinator.Produce(new PlayCardEvent(gameId, _second));
        var firstDiscard = ReadFirstDiscard(state).ToList();

        _ = coordinator.Produce(new PlayCardEvent(gameId, _second));
        var secondBattle = coordinator.Produce(new PlayCardEvent(gameId, _first));
        var secondDiscard = ReadFirstDiscard(state).ToList();
        var refilledZone = state.Entities.Get<Card>(three).Get<ZoneComponent>().CurrentZoneId;

        var opening = coordinator.Produce(new PlayCardEvent(gameId, _first));
        var statusBeforeLastPlay = state.Status;
        var finalBattle = coordinator.Produce(new PlayCardEvent(gameId, _second));

        // Assert
        firstBattle.OfType<GameWonEvent>().Should().BeEmpty();
        firstDiscard.Should().Equal(ace, three);

        secondBattle.Select(@event => @event.GetType()).Should().Equal(
            typeof(PlayCardEvent),
            typeof(HandRefilledEvent),
            typeof(CardPlayedEvent),
            typeof(BattleResolvedEvent));
        secondDiscard.Should().Equal(king, ace);
        refilledZone.Should().Be(_firstHand);

        opening.OfType<GameWonEvent>().Should().BeEmpty();
        statusBeforeLastPlay.Should().Be(GameStatus.Running);
        finalBattle.Select(@event => @event.GetType()).Should().Equal(
            typeof(PlayCardEvent),
            typeof(CardPlayedEvent),
            typeof(BattleResolvedEvent),
            typeof(GameWonEvent));
        finalBattle.OfType<GameWonEvent>().Should().ContainSingle()
            .Which.Should().Be(new GameWonEvent(gameId, _first));

        ReadFirstDiscard(state).Should().Equal(king, ace, three, two);
        state.Entities.Query<Card>().Should().HaveCount(4)
            .And.OnlyContain(card => card.Get<OwnerComponent>().CurrentOwnerId == _first);
        state.Status.Should().Be(GameStatus.Finished);
    }

    public void Dispose()
    {
        _dispatcher?.Dispose();
        _services.Dispose();
    }

    private TestGameStateBuilder CreatePlayerLayout()
    {
        return new TestGameStateBuilder()
            .WithPlayer(_second, PlayerRole.Participant)
            .WithPlayer(_first, PlayerRole.Participant)
            .WithHand(_firstHand, _first)
            .WithHand(_secondHand, _second);
    }

    private IEnumerable<EntityId> ReadFirstDiscard(GameState state)
    {
        return state.Entities.Query<Card>()
            .Where(card => card.Get<ZoneComponent>().CurrentZoneId == _firstDiscard)
            .OrderBy(card => card.Get<PositionComponent>().Position)
            .Select(card => card.Id);
    }

    private async Task<GameEventCoordinator> CreateCoordinatorAsync(
        GameId gameId,
        GameState state,
        ISystemFactory systemFactory,
        CancellationToken token)
    {
        var profile = new GameModule().GameProfile;
        var context = Mock.Of<IGameProfileContext>(x => x.Profile == profile, MockBehavior.Strict);

        var accessor = new Mock<IGameContextAccessor<IGameProfileContext>>(MockBehavior.Strict);
        accessor.Setup(x => x.GetContextAsync(gameId, token))
            .ReturnsAsync(context);

        var bus = new GameEventBus();
        var dispatcher = new GameEventDispatcher(state, bus, DebugLogger<GameEventDispatcher>.Instance);
        _dispatcher = dispatcher;

        var loader = new GamePipelineLoader(accessor.Object, dispatcher, dispatcher, systemFactory);
        await loader.LoadAsync(gameId, token);

        return new GameEventCoordinator(bus, dispatcher, dispatcher);
    }
}
