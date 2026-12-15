using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Replica;

/// <summary>
/// Retrieves match context from a remote host.
/// </summary>
/// <typeparam name="TContext">
/// The kind of match context provided by the remote host.
/// </typeparam>
public interface IRemoteMatchContextService<TContext>
    where TContext : IMatchContext
{
    /// <summary>
    /// Requests the context for the specified match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The context returned by the remote host.
    /// </returns>
    public Task<TContext> GetContextAsync(MatchId matchId, CancellationToken token);
}