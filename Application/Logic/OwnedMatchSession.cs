using System.Diagnostics;

using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Application.Logic;

public sealed class OwnedMatchSession : IOwnedMatchSession
{
    private bool _disposed;
    private bool _isFailed;

    private readonly IMatchSession _session;
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;
    private readonly ICoreLogger<OwnedMatchSession> _logger;

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private readonly Activity? _activity;
    private readonly ActivityContext _activityContext;

    public OwnedMatchSession(
        IMatchSession session,
        IApplicationDispatcher<IMatchApplicationEvent> dispatcher,
        ICoreLogger<OwnedMatchSession> logger)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;

        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;

        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;

        _activity = Telemetry.StartMatchSessionActivity(this);
        _activityContext = _activity?.Context ?? default;
    }

    /// <inheritdoc/>
    public MatchSessionId Id => _session.Id;

    /// <inheritdoc/>
    public MatchId MatchId => _session.MatchId;

    /// <inheritdoc/>
    public IReadOnlyMatchState State => _session.State;

    /// <inheritdoc/>
    public MatchVersion Version => _session.Version;

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(token);

        ThrowIfFailed();

        try
        {
            using var _ = Telemetry.StartMatchActivity(_session.MatchId, _activityContext);

            await _session.StartAsync(token);
        }
        catch (EngineException ex)
        {
            await ProduceEngineFailedEventAsync(ex, token);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <inheritdoc/>
    public async Task<CommandResult> ExecuteAsync(
        ICommand command,
        CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        ArgumentNullException.ThrowIfNull(command);

        token.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(token);

        ThrowIfFailed();

        try
        {
            using var _ = Telemetry.StartCommandActivity(command, _activityContext);

            return await _session.ExecuteAsync(command, token);
        }
        catch (EngineException ex)
        {
            await ProduceEngineFailedEventAsync(ex, token);

            return new(CommandStatus.Rejected, Version, CommandReason.EXCEPTION);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <inheritdoc/>
    public async Task SynchronizeAsync(CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(token);

        ThrowIfFailed();

        try
        {
            await _session.SynchronizeAsync(token);
        }
        catch (EngineException ex)
        {
            await ProduceEngineFailedEventAsync(ex, token);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _semaphore.Dispose();
        _activity?.Dispose();

        _disposed = true;
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Dispose();

        return ValueTask.CompletedTask;
    }

    private void ThrowIfFailed()
    {
        if (_isFailed)
        {
            throw new InvalidOperationException(
                "Session was failed and can't be used more.");
        }
    }

    private async Task ProduceEngineFailedEventAsync(
        EngineException exception,
        CancellationToken token)
    {
        _isFailed = true;

        _logger.LogError(exception, "Engine error was throwing.");

        await _dispatcher.PublishAsync(
            new MatchEngineFailedEvent(MatchId, Version, Id, exception),
            token);
    }
}
