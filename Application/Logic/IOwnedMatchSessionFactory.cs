using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

public interface IOwnedMatchSessionFactory
{
    public Task<IOwnedMatchSession> CreateAsync(MatchId matchId, CancellationToken token);
}
