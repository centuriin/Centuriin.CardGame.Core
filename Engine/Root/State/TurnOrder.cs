using System.Collections.Immutable;

using Centuriin.CardGame.Core.Engine.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Root.State;

/// <summary>
/// Stores the turn cycle and queue.
/// </summary>
/// <param name="Cycle">
/// The player entity identifiers in repeating turn order.
/// </param>
/// <param name="Queue">
/// Queued player entity identifiers, active player first.
/// </param>
public sealed record TurnOrder(ImmutableArray<EntityId> Cycle, ImmutableArray<EntityId> Queue);
