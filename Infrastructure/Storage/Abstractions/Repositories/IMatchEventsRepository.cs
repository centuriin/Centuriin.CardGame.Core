using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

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
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    public Task AddAsync(
        MatchId matchId,
        IMatchEventsBatch eventsBatch,
        CancellationToken token);

    /// <summary>
    /// Reads recorded event batches for a match after the specified version, ordered by version.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match whose recorded event batches are read.
    /// </param>
    /// <param name="version">
    /// The exclusive lower bound for the batch version.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The recorded event batches for <paramref name="matchId"/> after <paramref name="version"/>, ordered by version.
    /// </returns>
    /// <remarks>
    /// Duplicate versions are returned as recorded.
    /// </remarks>
    public Task<IReadOnlyList<IMatchEventsBatch>> ReadAfterAsync(
        MatchId matchId,
        MatchVersion version,
        CancellationToken token);
}