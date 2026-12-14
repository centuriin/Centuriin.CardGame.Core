using Centuriin.CardGame.Core.Engine.Models.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

/// <summary>
/// Identifies an entity and indexes its components by concrete type.
/// </summary>
public abstract class EntityBase
{
    private ComponentsCollection _components = new();

    /// <summary>
    /// Gets the identifier of this entity within its match.
    /// </summary>
    public EntityId Id { get; }

    /// <summary>
    /// Creates an <see cref="EntityBase"/>.
    /// </summary>
    /// <param name="id">
    /// The entity identifier.
    /// </param>
    protected EntityBase(EntityId id)
    {
        Id = id;
    }

    /// <summary>
    /// Creates an <see cref="EntityBase"/>.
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
    protected EntityBase(
        EntityId id,
        IEnumerable<ComponentBase> components)
        : this(id)
    {
        ArgumentNullException.ThrowIfNull(components);
        _components = new ComponentsCollection(components);
    }

    /// <summary>
    /// Copies the entity and its components.
    /// </summary>
    /// <returns>
    /// A copy with the same type and identifier.
    /// </returns>
    /// <remarks>
    /// Override to copy additional mutable state.
    /// </remarks>
    public virtual EntityBase Copy()
    {
        var copy = (EntityBase)MemberwiseClone();
        copy._components = new ComponentsCollection(
            _components.Select(component => component.Copy()));

        return copy;
    }

    /// <summary>
    /// Compares the entity's concrete type, identifier, and component values.
    /// </summary>
    /// <param name="other">
    /// The entity to compare with this instance.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if type, identifier, and components match.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="other"/> is <see langword="null"/>.
    /// </exception>
    public bool HasSameComponents(EntityBase other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Id == other.Id
            && GetType() == other.GetType()
            && _components.ToHashSet().SetEquals(other._components);
    }

    /// <summary>
    /// Gets a component by type.
    /// </summary>
    /// <typeparam name="T">
    /// The exact component type.
    /// </typeparam>
    /// <returns>
    /// The requested component.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The component is missing.
    /// </exception>
    public T Get<T>() where T : ComponentBase => _components.Get<T>();

    /// <summary>
    /// Checks for a component by type.
    /// </summary>
    /// <typeparam name="T">
    /// The exact component type.
    /// </typeparam>
    /// <returns>
    /// <see langword="true"/> if the component exists.
    /// </returns>
    public bool Has<T>() where T : ComponentBase => _components.Has<T>();

    /// <summary>
    /// Adds or replaces components by type.
    /// </summary>
    /// <param name="components">
    /// The components to store.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="components"/> is <see langword="null"/>.
    /// </exception>
    internal void Set(params IEnumerable<ComponentBase> components)
    {
        ArgumentNullException.ThrowIfNull(components);
        _components.Set(components);
    }

    /// <summary>
    /// Removes the component if present.
    /// </summary>
    /// <typeparam name="T">
    /// The exact component type.
    /// </typeparam>
    internal void Remove<T>() where T : ComponentBase => _components.Remove<T>();
}
