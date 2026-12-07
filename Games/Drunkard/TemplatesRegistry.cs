using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard;

internal sealed class TemplatesRegistry
{
    public static IEnumerable<TemplateBase> GetTemplates() =>
        GetCardTemplates()
            .Concat<TemplateBase>(GetZoneTemplates());

    public static IEnumerable<ZoneTemplate> GetZoneTemplates()
    {
        yield return new ZoneTemplate(
            new(53),
            [
                new ZoneRoleComponent(ZoneRole.Deck),
            ],
            ZoneScope.Singleton);

        yield return new ZoneTemplate(
            new(54),
            [
                new ZoneRoleComponent(ZoneRole.Hand),
                new HasPrimaryCards(3)
            ],
            ZoneScope.PerPlayer);

        yield return new ZoneTemplate(
            SlotTemplates.Table,
            [
                new ZoneRoleComponent(ZoneRole.Slot),
            ],
            ZoneScope.PerPlayer);

        yield return new ZoneTemplate(
            SlotTemplates.Discard,
            [
                new ZoneRoleComponent(ZoneRole.Slot),
            ],
            ZoneScope.PerPlayer);
    }

    public static IEnumerable<CardTemplate> GetCardTemplates() =>
        DefaultCardTemplatesRegistry.Templates52.Values;
}
