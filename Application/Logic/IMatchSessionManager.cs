using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

public interface IMatchSessionManager
{
    public Task<IMatchSession> OpenAsync(MatchId matchId, CancellationToken token);

    public Task CloseAsync(MatchId matchId, CancellationToken token);

    public ValueTask<IMatchSession?> FindAsync(MatchId matchId, CancellationToken token);
}
