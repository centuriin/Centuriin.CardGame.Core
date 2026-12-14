using Centuriin.CardGame.Core.Engine.Models.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;

/// <summary>
/// Represents a deck, hand, or other card location.
/// </summary>
public sealed class Zone : EntityBase, IEquatable<Zone>
{
    /// <summary>
    /// Creates an empty zone entity.
    /// </summary>
    /// <param name="id">
    /// The entity identifier.
    /// </param>
    public Zone(EntityId id) : base(id)
    {
    }

    /// <summary>
    /// Creates a zone with the supplied components.
    /// </summary>
    /// <param name="id">
    /// The entity identifier.
    /// </param>
    /// <param name="components">
    /// The initial components.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="components"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Multiple components have the same concrete type.
    /// </exception>
    public Zone(EntityId id, IEnumerable<ComponentBase> components)
        : base(id, components)
    {
    }

    /// <inheritdoc/>
    public bool Equals(Zone? other) =>
        other is not null
        && Id == other.Id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Zone);

    /// <inheritdoc/>
    public override int GetHashCode() => Id.GetHashCode();
}
