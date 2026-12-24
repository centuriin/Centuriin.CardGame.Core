using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic;

internal sealed class MasterMatchJournalHandler :
    IApplicationHandler<MatchRunningEvent>,
    IApplicationHandler<NewMatchEventsBatchCreatedEvent>
{
    private readonly IMatchEventsRepository _eventsRepository;

    public MasterMatchJournalHandler(IMatchEventsRepository eventsRepository)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;
    }

    public Task HandleAsync(MatchRunningEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return _eventsRepository.AppendAsync(@event.MatchId, @event.InitialEventsBatch, token);
    }

    public Task HandleAsync(NewMatchEventsBatchCreatedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return _eventsRepository.AppendAsync(@event.MatchId, @event.Batch, token);
    }
}
