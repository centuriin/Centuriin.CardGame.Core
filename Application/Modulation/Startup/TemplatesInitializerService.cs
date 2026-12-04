using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public sealed class TemplatesInitializerService : IStartupService
{
    private readonly IGameModulesCache _gameModulesCache;
    private readonly ITemplatesRepository _templatesRepository;

    public TemplatesInitializerService(
        IGameModulesCache gameModulesCache,
        ITemplatesRepository templatesRepository)
    {
        ArgumentNullException.ThrowIfNull(gameModulesCache);
        _gameModulesCache = gameModulesCache;

        ArgumentNullException.ThrowIfNull(templatesRepository);
        _templatesRepository = templatesRepository;
    }

    /// <inheritdoc/>
    public async Task StartupAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        foreach (var (gameType, module) in await _gameModulesCache.GetAllAsync(token))
        {
            if (!await _templatesRepository.HasTemplatesAsync(gameType, token))
            {
                await _templatesRepository.InitTemplatesAsync(
                    gameType,
                    module.Templates,
                    token);
            }
        }
    }
}
