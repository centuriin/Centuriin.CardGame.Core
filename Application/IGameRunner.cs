using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Creates, restores, and caches a session for a game description,
/// then starts it only when its status is Created.
/// </summary>
public interface IGameRunner
{
    /// <summary>
    /// Creates, restores, and caches a session for the supplied game
    /// description, then starts it only when its status is Created.
    /// </summary>
    /// <param name="description">
    /// The game description used to create the session.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The created game session.
    /// </returns>
    public Task<IGameSession> RunGameAsync(
        GameDescription description,
        CancellationToken token);
}