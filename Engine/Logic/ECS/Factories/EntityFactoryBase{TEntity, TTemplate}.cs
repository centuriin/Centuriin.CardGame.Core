using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;

/// <summary>
/// Creates entities with sequential identifiers from templates.
/// </summary>
/// <typeparam name="TEntity">
/// The entity type.
/// </typeparam>
/// <typeparam name="TTemplate">
/// The entity template type.
/// </typeparam>
public abstract class EntityFactoryBase<TEntity, TTemplate> :
    IEntityFactory<TEntity, TTemplate>
    where TEntity : EntityBase
    where TTemplate : TemplateBase
{
    private readonly IEntityIdProvider _entityIdProvider;

    /// <summary>
    /// Creates an <see cref="EntityFactoryBase{TEntity, TTemplate}"/>.
    /// </summary>
    /// <param name="entityIdProvider">
    /// The entity identifier allocator.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityIdProvider"/> is <see langword="null"/>.
    /// </exception>
    protected EntityFactoryBase(IEntityIdProvider entityIdProvider)
    {
        ArgumentNullException.ThrowIfNull(entityIdProvider);
        _entityIdProvider = entityIdProvider;
    }

    /// <inheritdoc/>
    public IReadOnlyList<EditableEntity<TEntity>> Create(
        params IReadOnlyCollection<TTemplate> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);

        var entities = new List<EditableEntity<TEntity>>(templates.Count);

        foreach (var template in templates)
        {
            entities.Add(new(CreateEntity(_entityIdProvider.GetNextId(), template)));
        }

        return entities;
    }

    /// <summary>
    /// Creates an entity with the supplied identifier and template components.
    /// </summary>
    /// <param name="id">
    /// The entity identifier.
    /// </param>
    /// <param name="template">
    /// The template containing the initial components.
    /// </param>
    /// <returns>
    /// The created instance.
    /// </returns>
    protected abstract TEntity CreateEntity(EntityId id, TTemplate template);
}