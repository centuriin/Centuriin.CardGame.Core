using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Carries a player's match request and settings.
/// </summary>
public sealed class MatchRequest
{
    /// <summary>
    /// Gets the match type identifier.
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
    /// Creates a <see cref="MatchRequest"/>.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="playerId">
    /// The external player identifier.
    /// </param>
    /// <param name="settings">
    /// The match-specific settings.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="settings"/> is <see langword="null"/>.
    /// </exception>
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
