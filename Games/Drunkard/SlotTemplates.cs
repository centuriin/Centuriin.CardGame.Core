using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard;

/// <summary>
/// Identifies the table and discard zone templates.
/// </summary>
internal static class SlotTemplates
{
    /// <summary>
    /// Gets the template identifier for a player's table zone.
    /// </summary>
    public static TemplateId Table { get; } = new(55);

    /// <summary>
    /// Gets the template identifier for a player's discard zone.
    /// </summary>
    public static TemplateId Discard { get; } = new(56);
}
