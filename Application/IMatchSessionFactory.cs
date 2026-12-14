using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Creates match sessions and their match-scoped dependencies.
/// </summary>
public interface IMatchSessionFactory
{
    /// <summary>
    /// Creates and loads a match session without starting it.
    /// </summary>
    /// <param name="description">
    /// The match description used to create the session.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The created match session.
    /// </returns>
    public Task<IMatchSession> CreateAsync(
        MatchDescription description,
        CancellationToken token);
}