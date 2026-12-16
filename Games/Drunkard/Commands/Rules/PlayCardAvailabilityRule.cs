using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Drunkard.Commands.Rules;

/// <summary>
/// Checks for a card the actor owns in their hand.
/// </summary>
internal sealed class PlayCardAvailabilityRule : ICommandRule<PlayCardCommand>
{
    /// <inheritdoc/>
    public CommandValidationResult Check(
        PlayCardCommand command,
        IReadOnlyMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(gameState);

        var entities = gameState.Entities;
        var actor = entities.Query<Player>()
            .WithComponent((PlayerIdentifierComponent x) => x.PlayerId == command.Actor)
            .SingleOrDefault();

        if (actor is null)
        {
            return CommandValidationResult.Rejected(CommandReason.UNKNOWN_ACTOR);
        }

        var hand = entities.Query<Zone>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == actor.Id)
            .WithComponent((ZoneRoleComponent x) => x.Role is ZoneRole.Hand)
            .Single();

        return entities.Query<Card>()
            .WithComponent((OwnerComponent x) => x.CurrentOwnerId == actor.Id)
            .WithComponent((ZoneComponent x) => x.CurrentZoneId == hand.Id)
            .Any()
            ? CommandValidationResult.Passed
            : CommandValidationResult.Rejected(DrunkardReason.EMPTY_HAND);
    }
}
