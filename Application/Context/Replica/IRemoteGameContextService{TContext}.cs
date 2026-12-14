using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

namespace Centuriin.CardGame.Core.Application.Context.Replica;

public interface IRemoteMatchContextService<TContext>
    where TContext : IMatchContext
{
    public Task<TContext> GetContextAsync(MatchId matchId, CancellationToken token);
}