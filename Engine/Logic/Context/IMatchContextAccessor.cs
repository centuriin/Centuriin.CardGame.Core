using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;

namespace Centuriin.CardGame.Core.Engine.Logic.Context;

/// <summary>
/// Loads the context required for a match operation.
/// </summary>
/// <typeparam name="TContext">
/// The match context type to load.
/// </typeparam>
public interface IMatchContextAccessor<TContext>
    where TContext : IMatchContext
{
    /// <summary>
    /// Loads the context associated with a match.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The context associated with the requested match.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<TContext> GetContextAsync(MatchId matchId, CancellationToken token);
}