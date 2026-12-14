using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Creates, restores, and caches a session for a match description,
/// then starts it only when its status is Created.
/// </summary>
public interface IMatchRunner
{
    /// <summary>
    /// Creates, restores, and caches a session for the supplied match
    /// description, then starts it only when its status is Created.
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
    public Task<IMatchSession> RunGameAsync(
        MatchDescription description,
        CancellationToken token);
}