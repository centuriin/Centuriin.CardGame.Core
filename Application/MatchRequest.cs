using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Describes a player's request to create a match with particular settings.
/// </summary>
public sealed class MatchRequest
{
    /// <summary>
    /// Gets the identifier of the match type.
    /// </summary>
    public GameTypeId GameTypeId { get; }

    /// <summary>
    /// Gets the external player identifier.
    /// </summary>
    public PlayerId PlayerId { get; }

    /// <summary>
    /// Gets the settings requested for the match.
    /// </summary>
    public IGameSettings Settings { get; }

    /// <summary>
    /// Initializes a new <see cref="MatchRequest"/> instance.
    /// </summary>
    /// <param name="gameTypeId">
    /// The identifier of the match type.
    /// </param>
    /// <param name="playerId">
    /// The external player identifier.
    /// </param>
    /// <param name="settings">
    /// The match-specific settings.
    /// </param>
    public MatchRequest(
        GameTypeId gameTypeId,
        PlayerId playerId,
        IGameSettings settings)
    {
        GameTypeId = gameTypeId;
        PlayerId = playerId;

        ArgumentNullException.ThrowIfNull(settings);
        Settings = settings;
    }
}
