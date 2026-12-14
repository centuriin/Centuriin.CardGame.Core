namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Defines a match's identifier, type, settings, and players.
/// </summary>
public sealed class MatchDescription
{
    /// <summary>
    /// Gets the identifier of the associated match.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the identifier of the match type.
    /// </summary>
    public GameTypeId GameTypeId { get; }

    /// <summary>
    /// Gets the match-specific settings.
    /// </summary>
    public IGameSettings GameSettings { get; }

    /// <summary>
    /// Gets the player identifiers in the match description.
    /// </summary>
    public IReadOnlyList<PlayerId> PlayerIds { get; }

    /// <summary>
    /// Initializes a new <see cref="MatchDescription"/> instance.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="gameTypeId">
    /// The identifier of the match type.
    /// </param>
    /// <param name="gameSettings">
    /// The match-specific settings.
    /// </param>
    /// <param name="playerIds">
    /// The player identifiers in the required order.
    /// </param>
    public MatchDescription(
        MatchId matchId,
        GameTypeId gameTypeId,
        IGameSettings gameSettings,
        IReadOnlyList<PlayerId> playerIds)
    {
        MatchId = matchId;
        GameTypeId = gameTypeId;

        ArgumentNullException.ThrowIfNull(gameSettings);
        GameSettings = gameSettings;

        ArgumentNullException.ThrowIfNull(playerIds);
        PlayerIds = playerIds;
    }
}