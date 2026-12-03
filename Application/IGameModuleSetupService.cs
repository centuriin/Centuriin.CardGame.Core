namespace Centuriin.CardGame.Core.Application;

public interface IGameModuleSetupService
{
    public Task SetupAsync(CancellationToken token);
}
