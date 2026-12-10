using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Context.Master;

public sealed class MasterRestorationContextAccessor :
    IGameContextAccessor<IRestorationContext>
{
    private readonly IGameEventsRepository _eventsRepository;
    private readonly IGameSessionsCache _sessionsCache;

    public MasterRestorationContextAccessor(
        IGameEventsRepository eventsRepository,
        IGameSessionsCache sessionsCache)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;

        ArgumentNullException.ThrowIfNull(sessionsCache);
        _sessionsCache = sessionsCache;
    }

    /// <inheritdoc/>
    public async Task<IRestorationContext> GetContextAsync(
        GameId gameId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (await _sessionsCache.FindAsync(gameId, token) is not { } session)
        {
            return new Context
            {
                GameId = gameId,
                Batches = []
            };
        }

        var batches = await _eventsRepository.ReadAfterAsync(
            gameId,
            session.Version,
            token);

        return new Context
        {
            GameId = gameId,
            Batches = batches
        };
    }

    private sealed record Context() : IRestorationContext
    {
        public required GameId GameId { get; init; }

        public required IReadOnlyList<IGameEventsBatch> Batches { get; init; }
    }
}
