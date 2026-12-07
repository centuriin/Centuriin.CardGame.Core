using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public sealed class TemplatesStartupService : IStartupService
{
    private readonly ITemplatesRepository _templatesRepository;

    public TemplatesStartupService(ITemplatesRepository templatesRepository)
    {
        ArgumentNullException.ThrowIfNull(templatesRepository);
        _templatesRepository = templatesRepository;
    }

    /// <inheritdoc/>
    public async Task StartupAsync(
        GameTypeId gameTypeId,
        IStartupProfile profile,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(profile);

        token.ThrowIfCancellationRequested();

        if (!await _templatesRepository.HasTemplatesAsync(gameTypeId, token))
        {
            await _templatesRepository.InitTemplatesAsync(
                gameTypeId,
                profile.GetTemplates(),
                token);
        }
    }
}
