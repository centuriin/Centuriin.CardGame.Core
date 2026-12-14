using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;

/// <summary>
/// Creates zone entities from templates with sequential identifiers.
/// </summary>
public sealed class ZoneFactory : EntityFactoryBase<Zone, ZoneTemplate>
{
    /// <summary>
    /// Creates a <see cref="ZoneFactory"/>.
    /// </summary>
    /// <param name="entityIdProvider">
    /// The entity identifier allocator.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityIdProvider"/> is <see langword="null"/>.
    /// </exception>
    public ZoneFactory(IEntityIdProvider entityIdProvider)
        : base(entityIdProvider)
    {
    }

    /// <inheritdoc/>
    protected override Zone CreateEntity(EntityId id, ZoneTemplate template) =>
        new(id, [.. template.Components, new TemplateComponent(template.Id)]);
}
