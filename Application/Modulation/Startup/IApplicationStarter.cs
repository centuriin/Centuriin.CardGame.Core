namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public interface IApplicationStarter
{
    public Task StartAsync(CancellationToken token);
}