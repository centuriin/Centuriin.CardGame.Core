using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Closes sessions after a local failure or confirmed match abort.
/// </summary>
public sealed class MatchSessionCloseHandler :
    IApplicationHandler<MatchEngineFailedEvent>,
    IApplicationHandler<MatchAbortedEvent>
{
    private readonly IMatchSessionManager _sessionManager;
    private readonly ICoreLogger<MatchSessionCloseHandler> _logger;

    /// <summary>
    /// Creates a handler that closes affected match sessions.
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
    public MatchSessionCloseHandler(
        IMatchSessionManager sessionManager,
        ICoreLogger<MatchSessionCloseHandler> logger)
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
    public async Task HandleAsync(MatchEngineFailedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        _logger.LogDebug(
            "{ApplicationEventType} was handled",
            @event.GetType().Name);


        await _sessionManager.CloseAsync(@event.SessionId, token);
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">
    /// The session manager has been disposed.
    /// </exception>
    public async Task HandleAsync(MatchAbortedEvent @event, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(@event);

        token.ThrowIfCancellationRequested();

        _logger.LogDebug(
            "{ApplicationEventType} was handled",
            @event.GetType().Name);

        await _sessionManager.CloseAsync(@event.MatchId, token);
    }
}
