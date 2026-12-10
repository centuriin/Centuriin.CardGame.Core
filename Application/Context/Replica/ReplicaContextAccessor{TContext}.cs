using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

namespace Centuriin.CardGame.Core.Application.Context.Replica;

public sealed class ReplicaContextAccessor<TContext> : IGameContextAccessor<TContext>
    where TContext : IGameContext
{
    private readonly IRemoteGameContextService<TContext> _removeService;

    public ReplicaContextAccessor(IRemoteGameContextService<TContext> remoteService)
    {
        ArgumentNullException.ThrowIfNull(remoteService);
        _removeService = remoteService;
    }

    /// <inheritdoc/>
    public Task<TContext> GetContextAsync(GameId gameId, CancellationToken token)
        => _removeService.GetContextAsync(gameId, token);
}
