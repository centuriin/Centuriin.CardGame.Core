using Centuriin.CardGame.Core.Engine.Models.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

/// <summary>
/// Identifies a template and supplies its initial components.
/// </summary>
public abstract class TemplateBase
{
    /// <summary>
    /// Gets the identifier of this entity template.
    /// </summary>
    public TemplateId Id { get; }

    /// <summary>
    /// Gets the components assigned to entities created from this template.
    /// </summary>
    public IReadOnlyCollection<ComponentBase> Components { get; }

    /// <summary>
    /// Creates a <see cref="TemplateBase"/>.
    /// </summary>
    /// <param name="id">
    /// The template identifier.
    /// </param>
    /// <param name="components">
    /// The initial components.
    /// </param>
    protected TemplateBase(TemplateId id, IReadOnlyCollection<ComponentBase> components)
    {
        Id = id;
        Components = components;
    }
}
