using Centuriin.CardGame.Core.Engine.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Dispatching;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.ECS.Systems;

/// <summary>
/// Produces a shuffled turn cycle at startup.
/// </summary>
public sealed class DefaultSetupTurnFlowSystem :
    ISystem,
    IProducingSubscriber<MatchStartedEvent>
{
    private readonly IRandomProvider _randomProvider;

    /// <summary>
    /// Creates a <see cref="DefaultSetupTurnFlowSystem"/>.
    /// </summary>
    /// <param name="randomProvider">
    /// The random provider used to shuffle the initial turn order.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="randomProvider"/> is <see langword="null"/>.
    /// </exception>
    public DefaultSetupTurnFlowSystem(IRandomProvider randomProvider)
    {
        ArgumentNullException.ThrowIfNull(randomProvider);
        _randomProvider = randomProvider;
    }

    /// <inheritdoc/>
    public void OnEvent(
        MatchStartedEvent @event,
        IReadOnlyMatchState readOnlyGameState,
        IMatchEventBusWriter eventBusWriter)
    {
        ArgumentNullException.ThrowIfNull(@event);
        ArgumentNullException.ThrowIfNull(readOnlyGameState);
        ArgumentNullException.ThrowIfNull(eventBusWriter);

        var orderedPlayerIds = _randomProvider
            .Shuffle(
                readOnlyGameState.Entities
                    .Query<Player>()
                    .WithComponent((PlayerRoleComponent x) =>
                        x.Role == PlayerRole.Participant)
                    .Select(x => x.Id))
            .ToList();

        eventBusWriter.Write(
            new TurnFlowDefinedEvent(
                @event.MatchId,
                orderedPlayerIds,
                isCycled: true));
    }
}
