using Centuriin.CardGame.Core.Drunkard.Events;
using Centuriin.CardGame.Core.Drunkard.Systems;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Systems;

public sealed class DisputeSystemTests
{
    [Theory(DisplayName = "Awards a tied bank to the only participant who has cards left.")]
    [InlineData(12, true, 12, 5)]
    [InlineData(15, false, 13, 0)]
    [Trait("Category", "Unit")]
    public void CanAwardTieToOnlyParticipantWithCards(
        int remainingCardZone,
        bool openingWins,
        int winnerDiscardId,
        int firstPosition)
    {
        // Arrange
        var first = new EntityId(1);
        var second = new EntityId(2);

        var firstOwner = new OwnerComponent(first);
        var secondOwner = new OwnerComponent(second);
        var slot = new ZoneRoleComponent(ZoneRole.Slot);
        var discard = new TemplateComponent(SlotTemplates.Discard);

        var firstDiscard = new Zone(new(12), [slot, discard, firstOwner]);
        var secondDiscard = new Zone(new(13), [slot, discard, secondOwner]);

        var hand = new ZoneRoleComponent(ZoneRole.Hand);
        var firstHand = new Zone(new(14), [hand, firstOwner]);
        var secondHand = new Zone(new(15), [hand, secondOwner]);

        var opening = new Card(new(20), [firstOwner, new ZoneComponent(new(10))]);
        var closing = new Card(new(21), [secondOwner, new ZoneComponent(new(11))]);
        var remaining = new Card(
            new(22),
            [new ZoneComponent(new(remainingCardZone)), new PositionComponent(4)]);

        var disputed = new BattleDisputedEvent(new(Guid.NewGuid()), opening.Id, closing.Id);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Get<Card>(opening.Id))
            .Returns(opening);
        entities.Setup(x => x.Get<Card>(closing.Id))
            .Returns(closing);
        entities.Setup(x => x.Query<Zone>())
            .Returns([firstDiscard, secondDiscard, firstHand, secondHand]);
        entities.Setup(x => x.Query<Card>())
            .Returns([opening, closing, remaining]);

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var events = new List<IMatchEvent>();
        var writer = new Mock<IMatchEventBusWriter>(MockBehavior.Strict);
        writer.Setup(x => x.Write(It.IsAny<IMatchEvent>()))
            .Callback<IMatchEvent>(events.Add);

        var system = new DisputeSystem();

        // Act
        system.OnEvent(disputed, state, writer.Object);

        // Assert
        var (winner, loser) = openingWins ? (first, second) : (second, first);
        events.Should().Equal(
            new BattleResolvedEvent(
                disputed.MatchId,
                opening.Id,
                closing.Id,
                winner,
                loser,
                new(winnerDiscardId),
                firstPosition));
    }
}
