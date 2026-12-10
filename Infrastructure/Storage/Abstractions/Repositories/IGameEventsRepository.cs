using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores batches of domain events.
/// </summary>
public interface IGameEventsRepository
{
    /// <summary>
    /// Stores an ordered batch of domain events for a game.
    /// </summary>
    /// <param name="gameId">
    /// The identifier of the game associated with the batch.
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
        GameId gameId,
        IGameEventsBatch eventsBatch,
        CancellationToken token);

    /// <summary>
    /// Reads recorded event batches for a game after the specified version, ordered by version.
    /// </summary>
    /// <param name="gameId">
    /// The identifier of the game whose recorded event batches are read.
    /// </param>
    /// <param name="version">
    /// The exclusive lower bound for the batch version.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The recorded event batches for <paramref name="gameId"/> after <paramref name="version"/>, ordered by version.
    /// </returns>
    /// <remarks>
    /// Duplicate versions are returned as recorded.
    /// </remarks>
    public Task<IReadOnlyList<IGameEventsBatch>> ReadAfterAsync(
        GameId gameId,
        GameVersion version,
        CancellationToken token);
}