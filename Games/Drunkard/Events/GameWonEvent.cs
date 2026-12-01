using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Drunkard.Events;

/// <summary>
/// Records the winner of a completed game of Drunkard.
/// </summary>
/// <param name="GameId">
/// The identifier of the completed game.
/// </param>
/// <param name="WinnerId">
/// The entity identifier of the winning participant.
/// </param>
public sealed record class GameWonEvent(GameId GameId, EntityId WinnerId) : IGameEvent;
