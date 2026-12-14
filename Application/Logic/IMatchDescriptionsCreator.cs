using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates and stores match descriptions.
/// </summary>
public interface IMatchDescriptionsCreator
{
    /// <summary>
    /// Creates and stores a description with a new match identifier.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="settings">
    /// The settings for the new match.
    /// </param>
    /// <param name="players">
    /// The players in the order to preserve in the description.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The stored match description.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="settings"/> or <paramref name="players"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<MatchDescription> CreateAsync(
        GameTypeId gameTypeId,
        IGameSettings settings,
        IEnumerable<PlayerId> players,
        CancellationToken token);
}
