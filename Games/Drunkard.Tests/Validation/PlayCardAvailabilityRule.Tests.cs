using Centuriin.CardGame.Core.Drunkard.Commands;
using Centuriin.CardGame.Core.Drunkard.Commands.Validation;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;

using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests.Validation;

public sealed class PlayCardAvailabilityRuleTests
{
    [Theory(DisplayName = "Playing a card requires a card owned by the command actor in their hand.")]
    [InlineData(10, 1, true)]
    [InlineData(12, 1, false)]
    [InlineData(13, 2, false)]
    [Trait("Category", "Unit")]
    public void CanCheckPlayCardAvailability(
        int cardZoneId,
        int cardOwnerId,
        bool expected)
    {
        // Arrange
        var player = new EntityId(1);
        var opponent = new EntityId(2);
        var actor = new PlayerId(Guid.NewGuid());
        var hand = new EntityId(10);
        var table = new EntityId(11);
        var discard = new EntityId(12);
        var opponentHand = new EntityId(13);
        var card = new Card(new(20), [
            new OwnerComponent(new(cardOwnerId)),
            new ZoneComponent(new(cardZoneId)),
            new PositionComponent(0)
        ]);

        var gameState = new TestGameStateBuilder()
            .WithPlayer(player, PlayerRole.Participant)
            .WithPlayer(opponent, PlayerRole.Participant)
            .WithSlot(new(14), opponent, SlotTemplates.Table)
            .WithHand(hand, player)
            .WithSlot(table, player, SlotTemplates.Table)
            .WithHand(opponentHand, opponent)
            .WithSlot(discard, player, SlotTemplates.Discard)
            .WithSlot(new(15), opponent, SlotTemplates.Discard)
            .WithCard(card)
            .Build();
        _ = gameState.Entities.Get<Player>(player).Set(new PlayerIdentifierComponent(actor));
        _ = gameState.Entities.Get<Player>(opponent).Set(new PlayerIdentifierComponent(new(Guid.NewGuid())));
        gameState.TurnAutomat.SetCycle([opponent, player]);

        var command = new PlayCardCommand(
            new(Guid.NewGuid()),
            actor);
        var rule = new PlayCardAvailabilityRule();

        // Act
        var result = rule.Check(command, gameState);

        // Assert
        result.Should().Be(expected);
    }
}
