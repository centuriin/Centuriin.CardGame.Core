namespace Centuriin.CardGame.Core.Engine.Models.ECS.Templates;

/// <summary>
/// Controls how many zones are created from a zone template.
/// </summary>
public enum ZoneScope
{
    /// <summary>
    /// Unspecified.
    /// </summary>
    None,
    /// <summary>
    /// Create one shared zone from the template.
    /// </summary>
    Singleton,
    /// <summary>
    /// Create one zone for each participant.
    /// </summary>
    PerPlayer
}
