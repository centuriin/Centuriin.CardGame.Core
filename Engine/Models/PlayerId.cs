namespace Centuriin.CardGame.Core.Engine.Models;

/// <summary>
/// Identifies a player outside a match.
/// </summary>
/// <param name="Value">
/// The underlying unique identifier.
/// </param>
public readonly record struct PlayerId(Guid Value)
{
    /// <summary>
    /// Gets the reserved identifier used by the system player.
    /// </summary>
    public static PlayerId System { get; } =
        new(Guid.Parse("00000000-0000-7000-8000-000000000000"));
}