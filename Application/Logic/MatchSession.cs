using System.Diagnostics;

using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Application.Logic;

using IMatchRestorationContextAccessor = IMatchContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>;

/// <summary>
/// Runs engine operations and publishes session notifications.
/// </summary>
public sealed class MatchSession : IMatchSession
{
    private bool _isDisposed;

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private readonly Activity? _sessionActivity;
    private readonly ActivityContext _activityContext;

    private readonly IMatch _game;
    private readonly IMatchRestorationContextAccessor _restorationContextAccessor;
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;

    /// <inheritdoc/>
    public MatchId MatchId => _game.Id;

    /// <inheritdoc/>
    public IReadOnlyMatchState State => _game.State;

    /// <inheritdoc/>
    public MatchVersion Version => _game.Version;

    /// <summary>
    /// Creates a <see cref="MatchSession"/>.
    /// </summary>
    /// <param name="match">
    /// The match instance.
    /// </param>
    /// <param name="restorationContextAccessor">
    /// The accessor used to load the restoration context for the match.
    /// </param>
    /// <param name="dispatcher">
    /// The dispatcher used to publish application notifications.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="match"/>, <paramref name="restorationContextAccessor"/>, or
    /// <paramref name="dispatcher"/> is <see langword="null"/>.
    /// </exception>
    public MatchSession(
        IMatch match,
        IMatchRestorationContextAccessor restorationContextAccessor,
        IApplicationDispatcher<IMatchApplicationEvent> dispatcher)
    {
        ArgumentNullException.ThrowIfNull(match);
        _game = match;

        ArgumentNullException.ThrowIfNull(restorationContextAccessor);
        _restorationContextAccessor = restorationContextAccessor;

        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;

        _sessionActivity = Telemetry.StartGameSessionActivity(this);
        _activityContext = _sessionActivity?.Context ?? default;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(token);

        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            using var _ = Telemetry.StartGameActivity(_game.Id, _activityContext);

            var engineResult = _game.Start();

            await (engineResult switch
            {
                ExecutedResult executed =>
                    _dispatcher.PublishAsync(
                        new MatchRunningEvent(_game.Id, executed.Batch),
                        token),

                PreparedResult prepared =>
                    _dispatcher.PublishAsync(
                        new MatchPreparedEvent(_game.Id, prepared.MatchVersion),
                        token),

                _ => throw new InvalidOperationException(
                    $"Engine result type {engineResult.GetType().Name} can't be handled.")
            });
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
        ArgumentNullException.ThrowIfNull(command);

        token.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(token);

        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            using var _ = Telemetry.StartCommandActivity(command, _activityContext);

            var engineResult = _game.Execute(command);

            switch (engineResult)
            {
                case ExecutedResult executed:
                    await _dispatcher.PublishAsync(
                        new NewMatchEventsBatchCreatedEvent(_game.Id, executed.Batch),
                        token);

                    return new(CommandStatus.Executed, executed.MatchVersion);

                case RejectedResult rejected:
                    await _dispatcher.PublishAsync(
                        new MatchCommandDeclinedEvent(
                            _game.Id,
                            rejected.MatchVersion,
                            command,
                            rejected.StatusCode),
                        token);

                    return new(
                        CommandStatus.Rejected,
                        rejected.MatchVersion,
                        rejected.StatusCode);

                case PreparedResult prepared:
                    await _dispatcher.PublishAsync(
                        new MatchCommandPreparedEvent(
                            _game.Id,
                            prepared.MatchVersion,
                            command),
                        token);

                    return new(CommandStatus.Prepared, prepared.MatchVersion);

                default:
                    throw new InvalidOperationException(
                        $"Engine result type {engineResult.GetType().Name} can't be handled.");
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <inheritdoc/>
    public async Task SynchronizeAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        await _semaphore.WaitAsync(token);

        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            var context = await _restorationContextAccessor.GetContextAsync(
                new(MatchId, Version),
                token);

            if (context.Batches.Count == 0)
            {
                return;
            }

            _game.Apply(context.Batches);

            await _dispatcher.PublishAsync(
                new MatchRestoredEvent(_game.Id, _game.Version),
                token);
        }
        finally 
        { 
            _semaphore.Release(); 
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _sessionActivity?.Dispose();
        _semaphore.Dispose();

        _isDisposed = true;
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        if (_isDisposed)
        {
            return ValueTask.CompletedTask;
        }

        _sessionActivity?.Dispose();
        _semaphore.Dispose();

        _isDisposed = true;

        return ValueTask.CompletedTask;
    }
}
