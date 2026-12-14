using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

public interface IMatchDescriptionsCreator
{
    public Task<MatchDescription> CreateAsync(
        GameTypeId gameTypeId,
        IGameSettings settings,
        IEnumerable<PlayerId> players,
        CancellationToken token);
}
