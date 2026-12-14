using Centuriin.CardGame.Core.Engine.Models.ECS.Components;

namespace Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

/// <summary>
/// Defines a zone's initial components and creation scope.
/// </summary>
public sealed class ZoneTemplate : TemplateBase
{
    /// <summary>
    /// Gets whether the zone is shared or per player.
    /// </summary>
    public ZoneScope Scope { get; }

    /// <summary>
    /// Creates a <see cref="ZoneTemplate"/>.
    /// </summary>
    /// <param name="id">
    /// The template identifier.
    /// </param>
    /// <param name="components">
    /// The initial components.
    /// </param>
    /// <param name="scope">
    /// Whether to create a shared zone or a separate zone for each participant.
    /// </param>
    public ZoneTemplate(
        TemplateId id,
        IReadOnlyCollection<ComponentBase> components,
        ZoneScope scope) : base(id, components)
    {
        Scope = scope;
    }
}
