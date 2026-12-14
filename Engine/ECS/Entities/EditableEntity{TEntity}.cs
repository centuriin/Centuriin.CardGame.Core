using Centuriin.CardGame.Core.Engine.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.ECS.Entities;

/// <summary>
/// Wraps an entity and provides operations for editing its components.
/// </summary>
/// <typeparam name="TEntity">
/// The type of entity being edited.
/// </typeparam>
public readonly struct EditableEntity<TEntity>
    where TEntity : EntityBase
{
    private readonly TEntity _entity;

    /// <inheritdoc cref="EntityBase.Id"/>
    public EntityId Id => _entity.Id;

    /// <summary>
    /// Gets the underlying entity.
    /// </summary>
    public TEntity Entity => _entity;

    /// <summary>
    /// Creates an <see cref="EditableEntity{TEntity}"/>.
    /// </summary>
    /// <param name="entity">
    /// The entity to wrap and edit.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entity"/> is <see langword="null"/>.
    /// </exception>
    internal EditableEntity(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _entity = entity;
    }

    /// <inheritdoc cref="EntityBase.Get{T}"/>
    public T Get<T>() where T : ComponentBase => _entity.Get<T>();

    /// <inheritdoc cref="EntityBase.Has{T}"/>
    public bool Has<T>() where T : ComponentBase => _entity.Has<T>();

    /// <inheritdoc cref="ComponentsCollection.Set"/>
    /// <returns>
    /// This wrapper for further component edits.
    /// </returns>
    public EditableEntity<TEntity> Set(params IEnumerable<ComponentBase> components)
    {
        ArgumentNullException.ThrowIfNull(components);

        _entity.Set(components);

        return this;
    }

    /// <inheritdoc cref="ComponentsCollection.Remove{T}"/>
    /// <returns>
    /// This wrapper for further component edits.
    /// </returns>
    public EditableEntity<TEntity> Remove<T>() where T : ComponentBase
    {
        _entity.Remove<T>();

        return this;
    }

    /// <summary>
    /// Returns the entity referenced by an editable wrapper.
    /// </summary>
    /// <param name="c">
    /// The editable wrapper whose underlying entity is returned.
    /// </param>
    /// <returns>
    /// The underlying entity referenced by the wrapper.
    /// </returns>
    public static implicit operator TEntity(EditableEntity<TEntity> c) => c._entity;
}
