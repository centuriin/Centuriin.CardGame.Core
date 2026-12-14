namespace Centuriin.CardGame.Core.Engine.Models.ECS.Components.Players;

/// <summary>
/// Links a player entity to its external player identifier.
/// </summary>
public sealed record class PlayerIdentifierComponent : ComponentBase
{
    /// <summary>
    /// Gets the built-in system player value.
    /// </summary>
    public static PlayerIdentifierComponent System { get; } = new(PlayerId.System);

    /// <summary>
    /// Gets the external player identifier.
    /// </summary>
    public PlayerId PlayerId { get; }

    /// <summary>
    /// Creates a <see cref="PlayerIdentifierComponent"/>.
    /// </summary>
    /// <param name="playerId">
    /// The external player identifier.
    /// </param>
    public PlayerIdentifierComponent(PlayerId playerId)
    {
        PlayerId = playerId;
    }
}