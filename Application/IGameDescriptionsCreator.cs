using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

public interface IGameDescriptionsCreator
{
    public Task<GameDescription> CreateAsync(
        GameTypeId gameTypeId,
        IGameSettings settings,
        IEnumerable<PlayerId> players,
        CancellationToken token);
}
