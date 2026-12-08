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
    private readonly List<IGameEventsBatch> _batches = [];

    public IReadOnlyList<IGameEventsBatch> Batches => _batches;

    public ConsoleMatchJournal(IGameEventsRepository eventsRepository)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;
    }

    public Task HandleAsync(GameRunningEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return AppendAsync(@event.InitialEventsBatch, token);
    }

    public Task HandleAsync(NewGameEventsBatchCreatedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return AppendAsync(@event.Batch, token);
    }

    private async Task AppendAsync(IGameEventsBatch batch, CancellationToken token)
    {
        var expectedVersion = _batches.Count + 1;
        if (batch.GameVersion.Value != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Expected recorded batch version {expectedVersion}, but received {batch.GameVersion.Value}.");
        }

        await _eventsRepository.AddAsync(batch, token);
        _batches.Add(batch);
        System.Console.WriteLine($"Saved event batch version {batch.GameVersion.Value}.");
    }
}
