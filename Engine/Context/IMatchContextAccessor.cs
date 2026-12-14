namespace Centuriin.CardGame.Core.Engine.Context;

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
    /// The identifier of the match.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The context associated with the requested match.
    /// </returns>
    public Task<TContext> GetContextAsync(MatchId matchId, CancellationToken token);
}