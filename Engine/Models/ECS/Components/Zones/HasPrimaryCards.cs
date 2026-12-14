namespace Centuriin.CardGame.Core.Engine.Models.ECS.Components.Zones;

/// <summary>
/// Specifies a zone's starting card count.
/// </summary>
/// <param name="Count">
/// The number of cards dealt to the zone at match startup.
/// </param>
public sealed record class HasPrimaryCards(int Count) : ComponentBase;
