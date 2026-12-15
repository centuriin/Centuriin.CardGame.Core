using Centuriin.CardGame.Core.Application.Models.Modulation.Startup;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Modulation.Startup;

/// <summary>
/// Seeds missing player decks for a match type.
/// </summary>
public sealed class DecksStartupService : IStartupService
{
    private readonly IDecksRepository _decksRepository;

    /// <summary>
    /// Creates a <see cref="DecksStartupService"/>.
    /// </summary>
    /// <param name="decksRepository">
    /// The player deck repository.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="decksRepository"/> is <see langword="null"/>.
    /// </exception>
    public DecksStartupService(IDecksRepository decksRepository)
    {
        ArgumentNullException.ThrowIfNull(decksRepository);
        _decksRepository = decksRepository;
    }

    /// <inheritdoc/>
    public async Task StartupAsync(
        GameTypeId gameTypeId,
        IStartupProfile profile,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(profile);

        token.ThrowIfCancellationRequested();

        foreach (var (playerId, deck) in profile.GetPlayerDecks())
        {
            if (!await _decksRepository.HasDeckAsync(gameTypeId, playerId, token))
            {
                await _decksRepository.AddDeckAsync(gameTypeId, playerId, deck, token);
            }
        }
    }
}
