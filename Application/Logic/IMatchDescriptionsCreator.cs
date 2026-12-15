using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates and stores match descriptions.
/// </summary>
public interface IMatchDescriptionsCreator
{
    /// <summary>
    /// Validates and stores a description with a new match identifier.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="settings">
    /// The settings accepted by the selected game.
    /// </param>
    /// <param name="players">
    /// The participants in match order, each with a unique, non-system identifier.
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
    /// <exception cref="ArgumentException">
    /// The game rejects <paramref name="settings"/> or <paramref name="players"/>,
    /// or a participant identifier is reserved or repeated.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The game module or its description factory could not be resolved.
    /// </exception>
    public Task<MatchDescription> CreateAsync(
        GameTypeId gameTypeId,
        IGameSettings settings,
        IEnumerable<PlayerId> players,
        CancellationToken token);
}
