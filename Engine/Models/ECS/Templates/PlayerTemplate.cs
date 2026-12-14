using Centuriin.CardGame.Core.Engine.Models.ECS.Components;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Players;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

/// <summary>
/// Defines the components assigned to a newly created player.
/// </summary>
public sealed class PlayerTemplate : TemplateBase
{
    /// <summary>
    /// Creates a <see cref="PlayerTemplate"/>.
    /// </summary>
    /// <param name="id">
    /// The template identifier.
    /// </param>
    /// <param name="components">
    /// The initial components.
    /// </param>
    public PlayerTemplate(
        TemplateId id,
        IReadOnlyCollection<ComponentBase> components)
        : base(id, components)
    {
    }

    /// <summary>
    /// Creates a participant template for an external player.
    /// </summary>
    /// <param name="id">
    /// The external player identifier.
    /// </param>
    /// <returns>
    /// A template containing the participant role and external player identifier.
    /// </returns>
    public static PlayerTemplate CreateDefault(PlayerId id) =>
        new(
            new(),
            [
                new PlayerRoleComponent(PlayerRole.Participant),
                new PlayerIdentifierComponent(id)
            ]);
}
