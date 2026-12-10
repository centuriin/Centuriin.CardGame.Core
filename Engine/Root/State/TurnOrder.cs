using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Captures the repeating cycle and the remaining turns, starting with the active player.
/// </summary>
public sealed record TurnOrder(ImmutableArray<EntityId> Cycle, ImmutableArray<EntityId> Queue);
