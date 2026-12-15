using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models.Modulation;

/// <summary>
/// Validates match settings and participants before creating a description.
/// </summary>
public abstract class MatchDescriptionFactoryBase : IMatchDescriptionFactory
{
    /// <inheritdoc/>
    public MatchDescription Create(
        MatchId matchId,
        GameTypeId gameTypeId,
        IGameSettings settings,
        IReadOnlyList<PlayerId> players)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(players);

        var uniquePlayers = new HashSet<PlayerId>();

        foreach (var player in players)
        {
            if (player == PlayerId.System || !uniquePlayers.Add(player))
            {
                throw new ArgumentException(
                    "Participant IDs must be unique and cannot include the system ID.",
                    nameof(players));
            }
        }

        ValidateMatch(settings, players);

        return new MatchDescription(matchId, gameTypeId, settings, players);
    }

    /// <summary>
    /// Checks the game-specific requirements for a match.
    /// </summary>
    /// <param name="settings">
    /// The settings supplied for the match.
    /// </param>
    /// <param name="players">
    /// The ordered list of unique participant identifiers.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="settings"/> or <paramref name="players"/> violates a game rule.
    /// </exception>
    protected abstract void ValidateMatch(
        IGameSettings settings,
        IReadOnlyList<PlayerId> players);
}
