using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Components;

/// <summary>
/// Identifies the entity that currently owns an object.
/// </summary>
/// <param name="CurrentOwnerId">
/// The entity identifier of the current owner.
/// </param>
public sealed record class OwnerComponent(EntityId CurrentOwnerId) : ComponentBase;