using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Closes any active session for the aborted match.
/// </summary>
public sealed class MatchAbortedHandler : IApplicationHandler<MatchAbortedEvent>
{
    private readonly IMatchSessionManager _sessionManager;
    private readonly ICoreLogger<MatchAbortedHandler> _logger;

    /// <summary>
    /// Creates a handler for local match aborts.
    /// </summary>
    /// <param name="sessionManager">
    /// The manager that owns active sessions.
    /// </param>
    /// <param name="logger">
    /// The diagnostic logger.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="sessionManager"/> or <paramref name="logger"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MatchAbortedHandler(
        IMatchSessionManager sessionManager,
        ICoreLogger<MatchAbortedHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(sessionManager);
        _sessionManager = sessionManager;

        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">
    /// The session manager has been disposed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The active session is no longer available for removal.
    /// </exception>
    public async Task HandleAsync(MatchAbortedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        if (await _sessionManager.FindAsync(@event.MatchId, token) is not null)
        {
            await _sessionManager.CloseAsync(@event.MatchId, token);
        }

        _logger.LogDebug(
            "{ApplicationEventType} was handled",
            nameof(MatchAbortedEvent));
    }
}
