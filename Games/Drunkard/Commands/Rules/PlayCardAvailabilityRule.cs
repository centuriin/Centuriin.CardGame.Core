using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands.Rules;
using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Drunkard.Commands.Validation;

/// <summary>
/// Checks whether the active player owns a card in their hand.
/// </summary>
internal sealed class PlayCardAvailabilityRule : ICommandRule<PlayCardCommand>
{
    /// <inheritdoc/>
    public bool Check(PlayCardCommand command, IReadOnlyMatchState gameState)
    {
        var actorPlayerId = gameState.Entities
            .Query<Player>()
            .WithComponent((PlayerIdentifierComponent x) => x.PlayerId == command.Actor)
            .Single()
            .Id;

        var entities = gameState.Entities;

        var hand = entities.Query<Zone>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == actorPlayerId)
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .Single();

        return entities.Query<Card>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == actorPlayerId)
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id)
            .Any();
    }
}
