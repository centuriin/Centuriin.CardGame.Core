using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Commands.Rules;

/// <summary>
/// Checks whether the command actor is the active player.
/// </summary>
public sealed class ActorIsActivePlayerRule : ICommandRule<ICommand>
{
    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="gameState"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The command actor matches zero or multiple player entities.
    /// </exception>
    public bool Check(ICommand command, IReadOnlyMatchState gameState)
    {
        ArgumentNullException.ThrowIfNull(gameState);

        var actorEntityId = gameState.Entities
            .Query<Player>()
            .WithComponent((PlayerIdentifierComponent x) => x.PlayerId == command.Actor)
            .Select(x => x.Id)
            .Single();

        return gameState.TurnAutomat.ActivePlayer == actorEntityId;
    }
}
