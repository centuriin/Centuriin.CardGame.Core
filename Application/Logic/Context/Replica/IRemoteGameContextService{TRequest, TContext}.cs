using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Replica;

/// <summary>
/// Retrieves match context from a remote host.
/// </summary>
/// <typeparam name="TRequest">
/// The kind of match context request.
/// </typeparam>
/// <typeparam name="TContext">
/// The kind of match context provided by the remote host.
/// </typeparam>
public interface IRemoteMatchContextService<TRequest, TContext>
    where TRequest : IMatchContextRequest<TContext>
    where TContext : IMatchContext
{
    /// <summary>
    /// Requests the context for the specified match.
    /// </summary>
    /// <param name="request">
    /// The match context request.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The context returned by the remote host.
    /// </returns>
    public Task<TContext> GetContextAsync(TRequest request, CancellationToken token);
}