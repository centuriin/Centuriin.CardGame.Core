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
    /// The match id.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The initialized session, owned by the caller.
    /// </returns>
    /// <remarks>
    /// Startup is a separate operation. Failed initialization releases the session
    /// and its resources. Loader failures propagate without aborting the match.
    /// An engine error while applying recorded history triggers a local failure event.
    /// By default, the master records the match abort before publishing its
    /// confirmation, and the replica requests to leave the match.
    /// </remarks>
    /// <exception cref="EngineException">
    /// A game error occurred while loading the match or replaying its history.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IOwnedMatchSession> CreateAsync(
        MatchId matchId,
        CancellationToken token);
}
