using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models.Modulation;

/// <summary>
/// Creates validated match descriptions for a game.
/// </summary>
public interface IMatchDescriptionFactory
{
    /// <summary>
    /// Creates a match description after applying common and game-specific rules.
    /// </summary>
    /// <param name="matchId">
    /// The identifier for the new match.
    /// </param>
    /// <param name="gameTypeId">
    /// The game type identifier.
    /// </param>
    /// <param name="settings">
    /// The settings for the selected game.
    /// </param>
    /// <param name="players">
    /// The fixed list of participant identifiers in match order.
    /// </param>
    /// <returns>
    /// The description with the supplied identifiers, settings, and participants.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="settings"/> or <paramref name="players"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A participant identifier is reserved or repeated, or the game rejects
    /// <paramref name="settings"/> or <paramref name="players"/>.
    /// </exception>
    public MatchDescription Create(
        MatchId matchId,
        GameTypeId gameTypeId,
        IGameSettings settings,
        IReadOnlyList<PlayerId> players);
}
