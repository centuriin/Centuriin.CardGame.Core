using Centuriin.CardGame.Core.Engine.ECS.Components;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Cards;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Engine.ECS.Entities.Factories;

/// <summary>
/// Creates cards from templates with sequential IDs and template links.
/// </summary>
public sealed class CardFactory : EntityFactoryBase<Card, CardTemplate>
{
    /// <summary>
    /// Creates a <see cref="CardFactory"/>.
    /// </summary>
    /// <param name="entityIdProvider">
    /// The entity identifier allocator.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityIdProvider"/> is <see langword="null"/>.
    /// </exception>
    public CardFactory(IEntityIdProvider entityIdProvider)
        : base(entityIdProvider)
    {
    }

    /// <inheritdoc/>
    protected override Card CreateEntity(EntityId id, CardTemplate template)
        => new(id, [.. template.Components, new TemplateComponent(template.Id)]);
}
