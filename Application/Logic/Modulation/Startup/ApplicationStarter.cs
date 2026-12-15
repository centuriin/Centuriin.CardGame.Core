using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Startup;

/// <summary>
/// Runs the configured startup services for each registered match type.
/// </summary>
public sealed class ApplicationStarter : IApplicationStarter
{
    private readonly IGameModulesCache _gameModulesCache;

    private readonly IEnumerable<IStartupService> _startupServices;

    /// <summary>
    /// Creates an <see cref="ApplicationStarter"/>.
    /// </summary>
    /// <param name="gameModulesCache">
    /// The game module cache.
    /// </param>
    /// <param name="startupServices">
    /// The startup services in the order they should run.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="gameModulesCache"/> or <paramref name="startupServices"/> is
    /// <see langword="null"/>.
    /// </exception>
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
