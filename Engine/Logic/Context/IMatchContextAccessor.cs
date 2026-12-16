using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;

namespace Centuriin.CardGame.Core.Engine.Logic.Context;

/// <summary>
/// Loads the context required for a match operation.
/// </summary>
/// <typeparam name="TContext">
/// The match context type to load.
/// </typeparam>
/// <typeparam name="TRequest">
/// The context request type.
/// </typeparam>
public interface IMatchContextAccessor<TRequest, TContext>
    where TRequest : IMatchContextRequest<TContext>
    where TContext : IMatchContext
{
    /// <summary>
    /// Loads the context associated with a match.
    /// </summary>
    /// <param name="request">
    /// The request.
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
    public Task<TContext> GetContextAsync(TRequest request, CancellationToken token);
}