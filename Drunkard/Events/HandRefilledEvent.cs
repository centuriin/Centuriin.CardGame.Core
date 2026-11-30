using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records the cards moved from a participant's discard to their hand.
/// </summary>
/// <param name="GameId">
/// The identifier of the associated game.
/// </param>
/// <param name="HandId">
/// The destination hand.
/// </param>
/// <param name="CardIds">
/// The card identifiers in order from the earliest discard to the latest.
/// </param>
internal sealed record class HandRefilledEvent(
    GameId GameId,
    EntityId HandId,
    IReadOnlyCollection<EntityId> CardIds) : IGameEvent;
