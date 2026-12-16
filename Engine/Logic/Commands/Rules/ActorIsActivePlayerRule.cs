using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Engine.Logic.Commands.Rules;

/// <summary>
/// Checks whether the command actor is the active player.
/// </summary>
public sealed class ActorIsActivePlayerRule : ICommandRule<ICommand>
{
    /// <inheritdoc/>
    public CommandValidationResult Check(ICommand command, IReadOnlyMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(gameState);

        var actor = gameState.Entities
            .Query<Player>()
            .WithComponent((PlayerIdentifierComponent x) => x.PlayerId == command.Actor)
            .SingleOrDefault();

        if (actor is null)
        {
            return CommandValidationResult.Rejected(CommandReason.UNKNOWN_ACTOR);
        }

        return gameState.TurnAutomat.ActivePlayer == actor.Id
            ? CommandValidationResult.Passed
            : CommandValidationResult.Rejected(CommandReason.NOT_ACTIVE_PLAYER);
    }
}
