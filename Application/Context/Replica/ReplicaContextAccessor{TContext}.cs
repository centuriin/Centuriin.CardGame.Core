using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

namespace Centuriin.CardGame.Core.Application.Context.Replica;

public sealed class ReplicaContextAccessor<TContext> : IMatchContextAccessor<TContext>
    where TContext : IMatchContext
{
    private readonly IRemoteMatchContextService<TContext> _removeService;

    public ReplicaContextAccessor(IRemoteMatchContextService<TContext> remoteService)
    {
        ArgumentNullException.ThrowIfNull(remoteService);
        _removeService = remoteService;
    }

    /// <inheritdoc/>
    public Task<TContext> GetContextAsync(MatchId matchId, CancellationToken token)
        => _removeService.GetContextAsync(matchId, token);
}
