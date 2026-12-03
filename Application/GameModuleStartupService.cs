using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application;

public sealed class GameModuleStartupService : IGameModuleSetupService
{
    private readonly IGameModulesCache _gameModulesCache;
    private readonly ITemplatesRepository _templatesRepository;

    public GameModuleStartupService(
        IGameModulesCache gameModulesCache,
        ITemplatesRepository templatesRepository)
    {
        ArgumentNullException.ThrowIfNull(gameModulesCache);
        _gameModulesCache = gameModulesCache;

        ArgumentNullException.ThrowIfNull(templatesRepository);
        _templatesRepository = templatesRepository;
    }

    /// <inheritdoc/>
    public async Task SetupAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        foreach (var (gameType, module) in await _gameModulesCache.GetAllAsync(token))
        {
            await _templatesRepository.InitTemplatesAsync(
                gameType,
                module.Templates,
                token);
        }
    }
}
