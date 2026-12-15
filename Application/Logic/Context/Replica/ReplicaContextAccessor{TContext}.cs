using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Replica;

/// <summary>
/// Loads replica match context from a remote host.
/// </summary>
/// <typeparam name="TContext">
/// The kind of context needed by the replica.
/// </typeparam>
public sealed class ReplicaContextAccessor<TContext> : IMatchContextAccessor<TContext>
    where TContext : IMatchContext
{
    private readonly IRemoteMatchContextService<TContext> _removeService;

    /// <summary>
    /// Initializes a replica context accessor.
    /// </summary>
    /// <param name="remoteService">
    /// The remote context service.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="remoteService"/> is <see langword="null"/>.
    /// </exception>
    public ReplicaContextAccessor(IRemoteMatchContextService<TContext> remoteService)
    {
        ArgumentNullException.ThrowIfNull(remoteService);
        _removeService = remoteService;
    }

    /// <inheritdoc/>
    public Task<TContext> GetContextAsync(MatchId matchId, CancellationToken token)
        => _removeService.GetContextAsync(matchId, token);
}
