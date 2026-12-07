namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public sealed class ApplicationStarter : IApplicationStarter
{
    private readonly IGameModulesCache _gameModulesCache;

    private readonly IEnumerable<IStartupService> _startupServices;

    public ApplicationStarter(
        IGameModulesCache gameModulesCache,
        IEnumerable<IStartupService> startupServices)
    {
        ArgumentNullException.ThrowIfNull(gameModulesCache);
        _gameModulesCache = gameModulesCache;

        ArgumentNullException.ThrowIfNull(startupServices);
        _startupServices = startupServices;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken token)
    {
        foreach (var (gameType, module) in await _gameModulesCache.GetAllAsync(token))
        {
            foreach (var startupService in _startupServices)
            {
                await startupService.StartupAsync(gameType, module.StartupProfile, token);
            }
        }
    }
}
