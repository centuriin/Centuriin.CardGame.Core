using Centuriin.CardGame.Core.Engine.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.ECS.Entities;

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
    /// A new entity of the same type with the same identifier and copied components.
    /// </returns>
    /// <remarks>
    /// Derived entities should override this method to copy additional mutable
    /// references.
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
    /// <see langword="true"/> if the type, identifier, and component values match.
    /// Otherwise, <see langword="false"/>.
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

    /// <inheritdoc cref="ComponentsCollection.Get{T}"/>
    public T Get<T>() where T : ComponentBase => _components.Get<T>();

    /// <inheritdoc cref="ComponentsCollection.Has{T}"/>
    public bool Has<T>() where T : ComponentBase => _components.Has<T>();

    /// <inheritdoc cref="ComponentsCollection.Set"/>
    internal void Set(params IEnumerable<ComponentBase> components)
    {
        ArgumentNullException.ThrowIfNull(components);
        _components.Set(components);
    }

    /// <inheritdoc cref="ComponentsCollection.Remove{T}"/>
    internal void Remove<T>() where T : ComponentBase => _components.Remove<T>();
}
