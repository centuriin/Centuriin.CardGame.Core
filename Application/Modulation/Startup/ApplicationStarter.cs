namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public sealed class ApplicationStarter : IApplicationStarter
{
    private readonly IEnumerable<IStartupService> _startupServices;

    public ApplicationStarter(IEnumerable<IStartupService> startupServices)
    {
        ArgumentNullException.ThrowIfNull(startupServices);
        _startupServices = startupServices;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken token)
    {
        foreach (var startupService in _startupServices)
        {
            await startupService.StartupAsync(token);
        }
    }
}
