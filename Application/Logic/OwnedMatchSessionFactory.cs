using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

public sealed class OwnedMatchSessionFactory : IOwnedMatchSessionFactory
{
    private readonly IMatchSessionFactory _factory;

    public OwnedMatchSessionFactory(IMatchSessionFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <inheritdoc/>
    public async Task<IOwnedMatchSession> CreateAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var session = await _factory.CreateAsync(matchId, token);

        return new OwnedMatchSession(session);
    }
}
