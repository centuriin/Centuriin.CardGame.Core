using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;

/// <summary>
/// Represents a player within a match.
/// </summary>
public sealed class Player : EntityBase, IEquatable<Player>
{
    /// <summary>
    /// Creates a system player entity that owns the shared deck.
    /// </summary>
    public static Player System =>
        new(
            EntityId.Default,
            [
                new PlayerRoleComponent(PlayerRole.Bank),
                PlayerIdentifierComponent.System
            ]);

    /// <summary>
    /// Creates a player without components.
    /// </summary>
    /// <param name="id">
    /// The entity identifier.
    /// </param>
    public Player(EntityId id)
        : base(id) { }

    /// <summary>
    /// Creates a player with the supplied components.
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
    public Player(EntityId id, IEnumerable<ComponentBase> components)
        : base(id, components) { }

    /// <inheritdoc/>
    public bool Equals(Player? other) =>
        other is not null
        && Id == other.Id;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Player);

    /// <inheritdoc/>
    public override int GetHashCode() => Id.GetHashCode();
}