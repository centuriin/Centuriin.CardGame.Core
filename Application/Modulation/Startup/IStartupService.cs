namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public interface IStartupService
{
    public Task StartupAsync(CancellationToken token);
}