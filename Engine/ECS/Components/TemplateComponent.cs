using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Engine.ECS.Components;

/// <summary>
/// Identifies the template from which an entity was created.
/// </summary>
/// <param name="TemplateId">
/// The identifier of the source template.
/// </param>
public sealed record class TemplateComponent(TemplateId TemplateId) : ComponentBase;