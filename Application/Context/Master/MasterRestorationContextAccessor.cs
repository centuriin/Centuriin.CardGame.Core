using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;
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

        var session = await _sessionsCache.FindAsync(gameId, token);
        var version = session?.Version ?? GameVersion.Default;

        var batches = await _eventsRepository.ReadAfterAsync(gameId, version, token);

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
