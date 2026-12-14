using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;

/// <summary>
/// Allocates sequential entity identifiers within a match.
/// </summary>
public sealed class EntityIdProvider : IEntityIdProvider
{
    private EntityId _currentId = EntityId.Default;

    /// <inheritdoc/>
    public EntityId LastEntityId => _currentId;

    /// <inheritdoc/>
    public EntityId GetNextId() => ++_currentId;

    /// <inheritdoc/>
    public void SetInitialId(EntityId id) => _currentId = id;
}