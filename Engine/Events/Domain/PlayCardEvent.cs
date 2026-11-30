using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Events.Domain;

/// <summary>
/// Requests a card play by a player.
/// </summary>
/// <param name="GameId">
/// The identifier of the associated game.
/// </param>
/// <param name="PlayerId">
/// The entity identifier of the player playing a card.
/// </param>
public sealed record class PlayCardEvent(GameId GameId, EntityId PlayerId) : IGameEvent;
