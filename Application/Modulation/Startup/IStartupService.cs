using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public interface IStartupService
{
    public Task StartupAsync(
        GameTypeId gameTypeId, 
        IStartupProfile profile, 
        CancellationToken token);
}