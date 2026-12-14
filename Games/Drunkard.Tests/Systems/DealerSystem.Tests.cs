using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class DealerSystemTests
{
    [Theory(DisplayName = "Deals the shuffled deck to hands in rounds.")]
    [InlineData(36, new int[] { })]
    [InlineData(52, new int[] { })]
    [InlineData(36, new[] { 1 })]
    [InlineData(52, new[] { 71 })]
    [Trait("Category", "Unit")]
    public void CanDealEntireDeck(int deckSize, int[] startingCardCounts)
    {
        // Arrange
        var started = new MatchStartedEvent(new(Guid.NewGuid()));
        var participant = new PlayerRoleComponent(PlayerRole.Participant);

        var first = new Player(new(1), [participant]);
        var second = new Player(new(2), [participant]);
        var bank = new Player(new(3), [new PlayerRoleComponent(PlayerRole.Bank)]);

        var hand = new ZoneRoleComponent(ZoneRole.Hand);
        var startingCards = startingCardCounts.Select(count => new HasPrimaryCards(count)).ToArray();

        var deck = new Zone(new(10), [new ZoneRoleComponent(ZoneRole.Deck), new OwnerComponent(bank.Id)]);
        var firstHand = new Zone(new(11), [hand, new OwnerComponent(first.Id), .. startingCards]);
        var secondHand = new Zone(new(12), [hand, new OwnerComponent(second.Id)]);
        var slot = new Zone(new(13), [new ZoneRoleComponent(ZoneRole.Slot), new OwnerComponent(second.Id), .. startingCards]);

        var deckZone = new ZoneComponent(deck.Id);
        var cards = Enumerable.Range(100, deckSize)
            .Select(id => new Card(new(id), [deckZone]))
            .ToArray();

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([first, bank, second]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([slot, secondHand, deck, firstHand]);
        entities.Setup(x => x.Query<Card>())
            .Returns(cards);

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var random = new Mock<IRandomProvider>(MockBehavior.Strict);
        random.Setup(x => x.Shuffle(It.IsAny<IEnumerable<EntityId>>()))
            .Returns((IEnumerable<EntityId> ids) => ids.Reverse());

        var deals = new List<CardDealtEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<CardDealtEvent>()))
            .Callback<IMatchEvent>(e => deals.Add((CardDealtEvent)e));

        var system = new DealerSystem(random.Object);

        // Act
        system.OnEvent(started, state, writer.Object);

        // Assert
        deals.Should().OnlyContain(deal => deal.MatchId == started.MatchId);
        deals.Select(deal => deal.CardId).Should().Equal(cards.Reverse().Select(card => card.Id));

        var destinations = Enumerable.Range(0, deckSize / 2)
            .SelectMany(position => new[] { (firstHand.Id, position), (secondHand.Id, position) });
        deals.Select(deal => (deal.NewZoneId, deal.Position)).Should().Equal(destinations);
    }

    [Fact(DisplayName = "Applies the destination and position from a deal.")]
    [Trait("Category", "Unit")]
    public void CanApplyOrderedDeal()
    {
        // Arrange
        var owner = new EntityId(1);
        var zone = TestEntityFactory.CreateZone(new(11), [new OwnerComponent(owner)]);

        var rank = new RankComponent(CardRank.Ace);
        var card = TestEntityFactory.CreateCard(new(100), [
            new ZoneComponent(new(10)),
            new OwnerComponent(new(3)),
            rank
        ]);

        var deal = new CardDealtEvent(new(Guid.NewGuid()), card.Id, zone.Id, Position: 6);

        var entities = new Mock<IEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Zone>(zone.Id))
            .Returns(zone);
        entities.Setup(x => x.Get<Card>(card.Id))
            .Returns(card);

        var state = Mock.Of<IMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);
        var random = Mock.Of<IRandomProvider>(MockBehavior.Strict);

        var system = new DealerSystem(random);

        // Act
        system.OnEvent(deal, state);

        // Assert
        card.Get<ZoneComponent>().CurrentZoneId.Should().Be(zone.Id);
        card.Get<OwnerComponent>().CurrentOwnerId.Should().Be(owner);
        card.Get<PositionComponent>().Position.Should().Be(deal.Position);

        card.Get<RankComponent>().Should().BeSameAs(rank);
    }
}
