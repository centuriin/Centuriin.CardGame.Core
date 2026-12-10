using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Console;

internal sealed class ConsoleMatchJournal :
    IApplicationHandler<GameRunningEvent>,
    IApplicationHandler<NewGameEventsBatchCreatedEvent>
{
    private readonly IGameEventsRepository _eventsRepository;

    public ConsoleMatchJournal(IGameEventsRepository eventsRepository)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;
    }

    public Task HandleAsync(GameRunningEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return AppendAsync(@event.GameId, @event.InitialEventsBatch, token);
    }

    public Task HandleAsync(NewGameEventsBatchCreatedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return AppendAsync(@event.GameId, @event.Batch, token);
    }

    private async Task AppendAsync(GameId gameId, IGameEventsBatch batch, CancellationToken token)
    {
        await _eventsRepository.AddAsync(gameId, batch, token);
        System.Console.WriteLine($"Saved event batch version {batch.GameVersion.Value}.");
    }
}
