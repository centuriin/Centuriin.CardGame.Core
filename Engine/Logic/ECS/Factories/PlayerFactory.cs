using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;

/// <summary>
/// Creates player entities from templates with sequential identifiers.
/// </summary>
public sealed class PlayerFactory : EntityFactoryBase<Player, PlayerTemplate>
{
    /// <summary>
    /// Creates a <see cref="PlayerFactory"/>.
    /// </summary>
    /// <param name="entityIdProvider">
    /// The entity identifier allocator.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityIdProvider"/> is <see langword="null"/>.
    /// </exception>
    public PlayerFactory(IEntityIdProvider entityIdProvider)
        : base(entityIdProvider)
    {
    }

    /// <inheritdoc/>
    protected override Player CreateEntity(EntityId id, PlayerTemplate template)
        => new(id, [.. template.Components]);
}
