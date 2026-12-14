using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities.Zones;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

namespace Centuriin.CardGame.Core.Drunkard;

/// <summary>
/// Supplies the standard card and zone templates for Drunkard.
/// </summary>
internal sealed class TemplatesRegistry
{
    /// <summary>
    /// Enumerates every card and zone template used to initialize Drunkard.
    /// </summary>
    /// <returns>
    /// The standard card templates followed by the zone templates.
    /// </returns>
    public static IEnumerable<TemplateBase> GetTemplates() =>
        GetCardTemplates()
            .Concat<TemplateBase>(GetZoneTemplates());

    /// <summary>
    /// Enumerates templates for the shared deck and each player's zones.
    /// </summary>
    /// <returns>
    /// The deck, hand, table, and discard zone templates.
    /// </returns>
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

    /// <summary>
    /// Enumerates the templates for a standard 52-card deck.
    /// </summary>
    /// <returns>
    /// The full set of card templates available to Drunkard.
    /// </returns>
    public static IEnumerable<CardTemplate> GetCardTemplates() =>
        DefaultCardTemplatesRegistry.Templates52.Values;
}
