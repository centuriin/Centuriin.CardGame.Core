using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class DealerSystemTests
{
    [Theory(DisplayName = "Can deal the entire deck to participant hands regardless of starting-card counts.")]
    [InlineData(36, null)]
    [InlineData(52, null)]
    [InlineData(36, 1)]
    [InlineData(52, 71)]
    [Trait("Category", "Unit")]
    public void CanDealEntireDeck(int deckSize, int? startingCards)
    {
        // Arrange
        var gameId = new GameId(Guid.NewGuid());
        var first = new EntityId(81);
        var second = new EntityId(73);
        var bank = new EntityId(69);

        var deck = new Zone(new(40), [new ZoneRoleComponent(ZoneRole.Deck), new OwnerComponent(bank)]);
        var handRole = new ZoneRoleComponent(ZoneRole.Hand);
        List<ComponentBase> firstHandComponents = [handRole, new OwnerComponent(first)];
        List<ComponentBase> otherSlotComponents = [new ZoneRoleComponent(ZoneRole.Slot), new OwnerComponent(second)];

        if (startingCards is int count)
        {
            firstHandComponents.Add(new HasPrimaryCards(count));
            otherSlotComponents.Add(new HasPrimaryCards(count));
        }

        var firstHand = new Zone(new(29), firstHandComponents);
        var secondHand = new Zone(new(45), [handRole, new OwnerComponent(second)]);
        var otherSlot = new Zone(new(61), otherSlotComponents);
        var deckZone = new ZoneComponent(deck.Id);
        var cards = Enumerable.Range(100, deckSize)
            .Select(id => new Card(new(id), [deckZone]))
            .ToList();

        var state = new TestGameStateBuilder()
            .WithPlayer(first, PlayerRole.Participant)
            .WithPlayer(bank, PlayerRole.Bank)
            .WithPlayer(second, PlayerRole.Participant)
            .WithZone(otherSlot)
            .WithZone(secondHand)
            .WithZone(deck)
            .WithZone(firstHand)
            .WithCards(cards)
            .Build();

        var events = new List<IGameEvent>();
        var writer = new Mock<IGameEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IGameEvent>()))
            .Callback<IGameEvent>(events.Add);

        var system = new DealerSystem();

        // Act
        system.OnEvent(new GameStartedEvent(gameId), state, writer.Object);

        // Assert
        events.Should().HaveCount(deckSize).And.AllBeOfType<OrderedCardDealtEvent>();
        events.Should().OnlyContain(@event => @event.GameId == gameId);

        var deals = events.Cast<OrderedCardDealtEvent>().ToList();
        var dealtCardIds = deals.Select(deal => deal.CardId);
        dealtCardIds.Should().OnlyHaveUniqueItems();
        dealtCardIds.Should().BeEquivalentTo(cards.Select(card => card.Id));

        foreach (var round in deals.Chunk(2))
        {
            round.Select(deal => deal.NewZoneId).Should().Equal(firstHand.Id, secondHand.Id);
        }

        var order = Enumerable.Range(0, deckSize / 2);
        deals.Where(deal => deal.NewZoneId == firstHand.Id).Select(deal => deal.Position).Should().Equal(order);
        deals.Where(deal => deal.NewZoneId == secondHand.Id).Select(deal => deal.Position).Should().Equal(order);
    }

    [Fact(DisplayName = "Can apply an ordered deal to the recorded destination zone.")]
    [Trait("Category", "Unit")]
    public void CanApplyOrderedDeal()
    {
        // Arrange
        var owner = new EntityId(81);
        var zone = new Zone(new(61), [new ZoneRoleComponent(ZoneRole.Slot), new OwnerComponent(owner)]);
        var rank = new RankComponent(CardRank.Ace);
        var card = new Card(new(135), [new ZoneComponent(new(40)), new OwnerComponent(new(69)), rank]);

        var state = new TestGameStateBuilder()
            .WithZone(zone)
            .WithCard(card)
            .Build();

        var @event = new OrderedCardDealtEvent(new(Guid.NewGuid()), card.Id, zone.Id, Position: 6);
        var system = new DealerSystem();

        // Act
        system.OnEvent(@event, state);

        // Assert
        card.Get<ZoneComponent>().CurrentZoneId.Should().Be(zone.Id);
        card.Get<OwnerComponent>().CurrentOwnerId.Should().Be(owner);
        card.Get<PositionComponent>().Position.Should().Be(6);
        card.Get<RankComponent>().Should().BeSameAs(rank);
    }
}
