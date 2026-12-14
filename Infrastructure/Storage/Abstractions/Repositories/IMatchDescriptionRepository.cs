using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores and retrieves match descriptions.
/// </summary>
public interface IMatchDescriptionRepository
{
    /// <summary>
    /// Finds a match description by its identifier.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The matching value, or <see langword="null"/> when it is not found.
    /// </returns>
    public Task<MatchDescription?> FindAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Stores a match description.
    /// </summary>
    /// <param name="gameDescription">
    /// The match description containing players, type, and settings.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    public Task AddAsync(MatchDescription gameDescription, CancellationToken token);
}
