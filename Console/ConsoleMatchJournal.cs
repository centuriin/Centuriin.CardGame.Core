using Centuriin.CardGame.Core.Application.Logic;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Events;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Console;

/// <summary>
/// Stores authoritative event batches in the console host.
/// </summary>
internal sealed class ConsoleMatchJournal :
    IApplicationHandler<MatchRunningEvent>,
    IApplicationHandler<NewMatchEventsBatchCreatedEvent>
{
    private readonly IMatchEventsRepository _eventsRepository;

    /// <summary>
    /// Creates a <see cref="ConsoleMatchJournal"/>.
    /// </summary>
    /// <param name="eventsRepository">
    /// The repository used to append authoritative event batches.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="eventsRepository"/> is <see langword="null"/>.
    /// </exception>
    public ConsoleMatchJournal(IMatchEventsRepository eventsRepository)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;
    }

    /// <inheritdoc/>
    public Task HandleAsync(MatchRunningEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return AppendAsync(@event.MatchId, @event.InitialEventsBatch, token);
    }

    /// <inheritdoc/>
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
