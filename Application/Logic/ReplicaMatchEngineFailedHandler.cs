using Centuriin.CardGame.Core.Application.Models.Events;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Requests that the replica leave the match after a local engine failure.
/// </summary>
public sealed class ReplicaMatchEngineFailedHandler : IApplicationHandler<MatchEngineFailedEvent>
{
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;

    /// <summary>
    /// Creates a handler for replica match engine failures.
    /// </summary>
    /// <param name="dispatcher">
    /// The dispatcher for replica leave requests.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="dispatcher"/> is <see langword="null"/>.
    /// </exception>
    public ReplicaMatchEngineFailedHandler(IApplicationDispatcher<IMatchApplicationEvent> dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
    }

    /// <inheritdoc/>
    public Task HandleAsync(MatchEngineFailedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        return _dispatcher.PublishAsync(
            new MatchLeaveRequestedEvent(@event.MatchId, @event.MatchVersion),
            token);
    }
}
