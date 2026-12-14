using Centuriin.CardGame.Core.Engine.Models.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Cards;

/// <summary>
/// Represents a card in a match.
/// </summary>
public sealed class Card : EntityBase, IEquatable<Card>
{
    /// <summary>
    /// Creates a card with no components.
    /// </summary>
    /// <param name="id">
    /// The card entity identifier.
    /// </param>
    public Card(EntityId id) : base(id)
    {
    }

    /// <summary>
    /// Creates a <see cref="Card"/>.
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
    public Card(EntityId id, IEnumerable<ComponentBase> components)
        : base(id, components)
    {
    }

    /// <inheritdoc/>
    public bool Equals(Card? other) =>
        other is not null
        && other.Id == Id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Card);

    /// <inheritdoc/>
    public override int GetHashCode() => Id.GetHashCode();
}
