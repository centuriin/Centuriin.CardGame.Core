using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard;

internal static class SlotTemplates
{
    public static TemplateId Table { get; } = new(55);

    public static TemplateId Discard { get; } = new(56);
}
