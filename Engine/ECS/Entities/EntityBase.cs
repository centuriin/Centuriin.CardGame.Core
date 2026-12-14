using Centuriin.CardGame.Core.Engine.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.ECS.Entities;

/// <summary>
/// Provides an entity identifier and components indexed by their concrete types.
/// </summary>
public abstract class EntityBase
{
    private ComponentsCollection _components = new();

    /// <summary>
    /// Gets the identifier of this entity within its match.
    /// </summary>
    public EntityId Id { get; }

    /// <summary>
    /// Initializes a new <see cref="EntityBase"/> instance.
    /// </summary>
    /// <param name="id">
    /// The entity identifier.
    /// </param>
    protected EntityBase(EntityId id)
    {
        Id = id;
    }

    /// <summary>
    /// Initializes a new <see cref="EntityBase"/> instance.
    /// </summary>
    /// <param name="id">
    /// The entity identifier.
    /// </param>
    /// <param name="components">
    /// The components assigned to the entity or template.
    /// </param>
    protected EntityBase(
        EntityId id,
        IEnumerable<ComponentBase> components)
        : this(id)
    {
        ArgumentNullException.ThrowIfNull(components);
        _components = new ComponentsCollection(components);
    }

    /// <summary>
    /// Creates a copy of the concrete entity with a new collection of copied components.
    /// </summary>
    /// <remarks>
    /// Derived entities with additional mutable references should override this method
    /// and copy those references on the instance returned by the base implementation.
    /// </remarks>
    public virtual EntityBase Copy()
    {
        var copy = (EntityBase)MemberwiseClone();
        copy._components = new ComponentsCollection(
            _components.Select(component => component.Copy()));

        return copy;
    }

    /// <summary>
    /// Compares the concrete entity type, identifier and components.
    /// </summary>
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
