using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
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

public sealed class BattleSystemTests
{
    [Fact(DisplayName = "Ends the turn when the last card opens a battle.")]
    [Trait("Category", "Unit")]
    public void CanEndTurnWhenLastCardOpensBattle()
    {
        // Arrange
        var participant = new PlayerRoleComponent(PlayerRole.Participant);
        var first = new Player(new(1), [participant]);
        var second = new Player(new(2), [participant]);

        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var table = new TemplateComponent(SlotTemplates.Table);
        var firstTable = new Zone(new(10), [slot, table, new OwnerComponent(first.Id)]);
        var secondTable = new Zone(new(11), [slot, table, new OwnerComponent(second.Id)]);

        var card = new Card(
            new(20),
            [
                new ZoneComponent(firstTable.Id),
                new RankComponent(CardRank.Ace),
                new PositionComponent(0)
            ]);
        var played = new CardPlayedEvent(new(Guid.NewGuid()), first.Id, card.Id, firstTable.Id);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([first, second]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([firstTable, secondTable]);
        entities.Setup(x => x.Query<Card>())
            .Returns([card]);

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IMatchEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(events.Add);

        var system = new BattleSystem();

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        events.Should().Equal(new TurnEndedEvent(played.MatchId, first.Id));
    }

    [Theory(DisplayName = "Awards both cards to the higher rank.")]
    [InlineData(CardRank.Ace, CardRank.Two, true)]
    [InlineData(CardRank.Five, CardRank.Jack, false)]
    [Trait("Category", "Unit")]
    public void CanAwardBattleByRank(CardRank openingRank, CardRank closingRank, bool openingWins)
    {
        // Arrange
        var participant = new PlayerRoleComponent(PlayerRole.Participant);
        var first = new Player(new(1), [participant]);
        var second = new Player(new(2), [participant]);

        var firstOwner = new OwnerComponent(first.Id);
        var secondOwner = new OwnerComponent(second.Id);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var table = new TemplateComponent(SlotTemplates.Table);
        var discard = new TemplateComponent(SlotTemplates.Discard);

        var firstTable = new Zone(new(10), [slot, table, firstOwner]);
        var secondTable = new Zone(new(11), [slot, table, secondOwner]);
        var firstDiscard = new Zone(new(12), [slot, discard, firstOwner]);
        var secondDiscard = new Zone(new(13), [slot, discard, secondOwner]);
        var otherSlot = new Zone(new(14), [slot, new TemplateComponent(new(60)), firstOwner]);

        var opening = new Card(
            new(20),
            [
                new ZoneComponent(firstTable.Id),
                new RankComponent(openingRank),
                new PositionComponent(0)
            ]);
        var closing = new Card(
            new(21),
            [
                new ZoneComponent(secondTable.Id),
                new RankComponent(closingRank),
                new PositionComponent(0)
            ]);
        var otherCard = new Card(
            new(22),
            [new ZoneComponent(otherSlot.Id), new RankComponent(CardRank.Ace)]);

        var firstDiscardedCard = new Card(
            new(23),
            [new ZoneComponent(firstDiscard.Id), new PositionComponent(9)]);
        var secondDiscardedCard = new Card(
            new(24),
            [new ZoneComponent(secondDiscard.Id), new PositionComponent(9)]);

        var played = new CardPlayedEvent(new(Guid.NewGuid()), second.Id, closing.Id, secondTable.Id);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([second, first]);
        entities.Setup(x => x.Query<Zone>())
            .Returns([secondTable, firstDiscard, firstTable, secondDiscard, otherSlot]);
        entities.Setup(x => x.Query<Card>())
            .Returns([closing, otherCard, opening, firstDiscardedCard, secondDiscardedCard]);
        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IMatchEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(events.Add);

        var system = new BattleSystem();

        // Act
        system.OnEvent(played, state, writer.Object);

        // Assert
        var (winner, loser, discardId) = openingWins
            ? (first.Id, second.Id, firstDiscard.Id)
            : (second.Id, first.Id, secondDiscard.Id);
        events.Should().Equal(
            new BattleResolvedEvent(played.MatchId, opening.Id, closing.Id, winner, loser, discardId, FirstPosition: 10));
    }
}
