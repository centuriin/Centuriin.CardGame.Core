using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Records and publishes an authoritative match abort after an engine failure.
/// </summary>
public sealed class MasterMatchEngineFailedHandler : IApplicationHandler<MatchEngineFailedEvent>
{
    private readonly IMatchesRepository _matchesRepository;
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;

    /// <summary>
    /// Creates a handler for authoritative match engine failures.
    /// </summary>
    /// <param name="matchesRepository">
    /// The repository for authoritative match status.
    /// </param>
    /// <param name="dispatcher">
    /// The dispatcher for confirmed match aborts.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="matchesRepository"/> or <paramref name="dispatcher"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MasterMatchEngineFailedHandler(
        IMatchesRepository matchesRepository,
        IApplicationDispatcher<IMatchApplicationEvent> dispatcher)
    {
        ArgumentNullException.ThrowIfNull(matchesRepository);
        _matchesRepository = matchesRepository;

        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
    }

    /// <inheritdoc/>
    public async Task HandleAsync(MatchEngineFailedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        await _matchesRepository.UpdateStatusAsync(@event.MatchId, MatchStatus.Aborted, token);

        await _dispatcher.PublishAsync(
            new MatchAbortedEvent(@event.MatchId, @event.MatchVersion),
            token);
    }
}
