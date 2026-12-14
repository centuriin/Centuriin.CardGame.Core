using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Drunkard.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using FluentAssertions;

using Moq;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Commands.Rules;

public sealed class PlayCardAvailabilityRuleTests
{
    [Theory(DisplayName = "Requires a card the actor owns in their hand.")]
    [InlineData(10, 1, true)]
    [InlineData(11, 1, false)]
    [InlineData(12, 2, false)]
    [Trait("Category", "Unit")]
    public void CanCheckPlayCardAvailability(int cardZoneId, int cardOwnerId, bool expected)
    {
        // Arrange
        var actor = new PlayerId(Guid.NewGuid());
        var command = new PlayCardCommand(new(Guid.NewGuid()), actor);

        var player = new Player(new(1), [new PlayerIdentifierComponent(actor)]);
        var opponent = new Player(new(2), [new PlayerIdentifierComponent(new(Guid.NewGuid()))]);

        var hand = new ZoneRoleComponent(ZoneRole.Hand);
        var owner = new OwnerComponent(player.Id);
        Zone[] zones = [
            new(new(11), [new ZoneRoleComponent(ZoneRole.Slot), owner, new TemplateComponent(SlotTemplates.Discard)]),
            new(new(12), [hand, new OwnerComponent(opponent.Id)]),
            new(new(10), [hand, owner])
        ];

        var card = new Card(new(20), [new OwnerComponent(new(cardOwnerId)), new ZoneComponent(new(cardZoneId))]);

        var entities = new Mock<IReadOnlyEntitiesCollection>(MockBehavior.Strict);
        entities.Setup(x => x.Query<Player>())
            .Returns([opponent, player]);
        entities.Setup(x => x.Query<Zone>())
            .Returns(zones);
        entities.Setup(x => x.Query<Card>())
            .Returns([card]);

        var state = Mock.Of<IReadOnlyMatchState>(x => x.Entities == entities.Object, MockBehavior.Strict);

        var rule = new PlayCardAvailabilityRule();

        // Act
        var result = rule.Check(command, state);

        // Assert
        result.Should().Be(expected);
    }
}
