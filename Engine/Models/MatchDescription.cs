namespace Centuriin.CardGame.Core.Engine.Models;

/// <summary>
/// Defines a match's identifier, type, settings, and players.
/// </summary>
public sealed class MatchDescription
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the match type identifier.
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
    /// Creates a <see cref="MatchDescription"/>.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="gameSettings">
    /// The match-specific settings.
    /// </param>
    /// <param name="playerIds">
    /// The player identifiers in the required order.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="gameSettings"/> or <paramref name="playerIds"/> is
    /// <see langword="null"/>.
    /// </exception>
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