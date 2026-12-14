using Centuriin.CardGame.Core.Application;
using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Console;

internal sealed class ConsoleMatchJournal :
    IApplicationHandler<MatchRunningEvent>,
    IApplicationHandler<NewMatchEventsBatchCreatedEvent>
{
    private readonly IMatchEventsRepository _eventsRepository;

    public ConsoleMatchJournal(IMatchEventsRepository eventsRepository)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;
    }

    public Task HandleAsync(MatchRunningEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return AppendAsync(@event.MatchId, @event.InitialEventsBatch, token);
    }

    public Task HandleAsync(NewMatchEventsBatchCreatedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return AppendAsync(@event.MatchId, @event.Batch, token);
    }

    private async Task AppendAsync(MatchId matchId, IMatchEventsBatch batch, CancellationToken token)
    {
        await _eventsRepository.AddAsync(matchId, batch, token);
        System.Console.WriteLine($"Saved event batch version {batch.MatchVersion.Value}.");
    }
}
