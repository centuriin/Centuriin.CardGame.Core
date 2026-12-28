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

    private readonly IMatchSession _session;

    private readonly SemaphoreSlim _semaphore = new(initialCount: 1, maxCount: 1);

    private readonly Activity? _activity;
    private readonly ActivityContext _activityContext;

    /// <inheritdoc/>
    public MatchSessionId Id => _session.Id;

    /// <inheritdoc/>
    public MatchId MatchId => _session.MatchId;

    /// <inheritdoc/>
    public IReadOnlyMatchState State => _session.State;

    /// <inheritdoc/>
    public MatchVersion Version => _session.Version;

    /// <inheritdoc/>
    public bool IsFailed => _session.IsFailed;

    public OwnedMatchSession(IMatchSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;

        _activity = Telemetry.StartMatchSessionActivity(this);
        _activityContext = _activity?.Context ?? default;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(token);

        try
        {
            using var _ = Telemetry.StartMatchActivity(_session.MatchId, _activityContext);

            await _session.StartAsync(token);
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

        try
        {
            using var _ = Telemetry.StartCommandActivity(command, _activityContext);

            return await _session.ExecuteAsync(command, token);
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

        try
        {
            await _session.SynchronizeAsync(token);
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
}
