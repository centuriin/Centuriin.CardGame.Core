using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Modulation.Startup;

public sealed class DecksStartupService : IStartupService
{
    private readonly IDecksRepository _decksRepository;

    public DecksStartupService(IDecksRepository decksRepository)
    {
        ArgumentNullException.ThrowIfNull(decksRepository);
        _decksRepository = decksRepository;
    }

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
