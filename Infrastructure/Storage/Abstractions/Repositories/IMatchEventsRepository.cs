using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores batches of domain events.
/// </summary>
public interface IMatchEventsRepository
{
    /// <summary>
    /// Stores an ordered batch of domain events for a match.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match associated with the batch.
    /// </param>
    /// <param name="eventsBatch">
    /// The ordered batch of domain events to store.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="eventsBatch"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task AddAsync(
        MatchId matchId,
        IMatchEventsBatch eventsBatch,
        CancellationToken token);

    /// <summary>
    /// Reads a match's batches after the given version.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match whose recorded event batches are read.
    /// </param>
    /// <param name="version">
    /// The exclusive lower bound for the batch version.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// Consecutive batches after <paramref name="version"/>, ordered by version.
    /// The collection is empty when there are no later batches.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The selected history contains a duplicate version or a gap between batches.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<BatchesCollection> ReadAfterAsync(
        MatchId matchId,
        MatchVersion version,
        CancellationToken token);
}