using Centuriin.CardGame.Core.Application.Models.Modulation.Startup;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Startup;

/// <summary>
/// Initializes templates for a match type when they are missing.
/// </summary>
public sealed class TemplatesStartupService : IStartupService
{
    private readonly ITemplatesRepository _templatesRepository;

    /// <summary>
    /// Creates a <see cref="TemplatesStartupService"/>.
    /// </summary>
    /// <param name="templatesRepository">
    /// The template repository.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="templatesRepository"/> is <see langword="null"/>.
    /// </exception>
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
