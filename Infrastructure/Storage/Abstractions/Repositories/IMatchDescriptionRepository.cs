using Centuriin.CardGame.Core.Engine.Models;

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
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The stored match description, or <see langword="null"/> if one is missing.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<MatchDescription?> FindAsync(MatchId matchId, CancellationToken token);

    /// <summary>
    /// Stores a match description.
    /// </summary>
    /// <param name="gameDescription">
    /// The match description, including players, type, and settings.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="gameDescription"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task AddAsync(MatchDescription gameDescription, CancellationToken token);
}
