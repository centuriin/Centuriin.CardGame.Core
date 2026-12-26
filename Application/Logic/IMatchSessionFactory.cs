using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates match sessions and their match-scoped dependencies.
/// </summary>
public interface IMatchSessionFactory
{
    /// <summary>
    /// Loads the match, creates its session, and replays its recorded history.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The initialized session, owned by the caller.
    /// </returns>
    /// <remarks>
    /// Startup is a separate operation. Failed initialization releases the session
    /// and its resources. Replay follows the failure behavior of
    /// <see cref="IMatchSession.SynchronizeAsync"/>.
    /// </remarks>
    /// <exception cref="EngineException">
    /// Loading the match or synchronizing the session raised an engine exception.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IOwnedMatchSession> CreateAsync(
        MatchId matchId,
        CancellationToken token);
}
