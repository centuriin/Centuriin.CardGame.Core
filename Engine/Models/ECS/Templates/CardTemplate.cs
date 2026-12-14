using Centuriin.CardGame.Core.Engine.Models.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

/// <summary>
/// Defines the components assigned to a newly created card.
/// </summary>
public sealed class CardTemplate : TemplateBase
{
    /// <summary>
    /// Creates a <see cref="CardTemplate"/>.
    /// </summary>
    /// <param name="id">
    /// The template identifier.
    /// </param>
    /// <param name="components">
    /// The initial components.
    /// </param>
    public CardTemplate(
        TemplateId id,
        IReadOnlyCollection<ComponentBase> components) : base(id, components)
    {
    }
}