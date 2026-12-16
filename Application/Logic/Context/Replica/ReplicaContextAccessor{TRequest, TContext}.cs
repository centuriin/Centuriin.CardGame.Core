using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Replica;

/// <summary>
/// Loads replica match context from a remote host.
/// </summary>
/// <typeparam name="TRequest">
/// The kind of context request.
/// </typeparam>
/// <typeparam name="TContext">
/// The kind of context needed by the replica.
/// </typeparam>
public sealed class ReplicaContextAccessor<TRequest, TContext> :
    IMatchContextAccessor<TRequest, TContext>
    where TRequest : IMatchContextRequest<TContext>
    where TContext : IMatchContext
{
    private readonly IRemoteMatchContextService<TRequest, TContext> _removeService;

    /// <summary>
    /// Initializes a replica context accessor.
    /// </summary>
    /// <param name="remoteService">
    /// The remote context service.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="remoteService"/> is <see langword="null"/>.
    /// </exception>
    public ReplicaContextAccessor(IRemoteMatchContextService<TRequest, TContext> remoteService)
    {
        ArgumentNullException.ThrowIfNull(remoteService);
        _removeService = remoteService;
    }

    /// <inheritdoc/>
    public Task<TContext> GetContextAsync(TRequest request, CancellationToken token)
        => _removeService.GetContextAsync(request, token);
}
