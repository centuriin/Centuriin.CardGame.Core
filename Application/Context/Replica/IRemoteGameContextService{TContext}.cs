using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

namespace Centuriin.CardGame.Core.Application.Context.Replica;

public interface IRemoteGameContextService<TContext>
    where TContext : IGameContext
{
    public Task<TContext> GetContextAsync(GameId gameId, CancellationToken token);
}