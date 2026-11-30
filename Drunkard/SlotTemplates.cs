using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard;

internal static class SlotTemplates
{
    public static TemplateId Table { get; } = new(4);

    public static TemplateId Discard { get; } = new(5);
}
