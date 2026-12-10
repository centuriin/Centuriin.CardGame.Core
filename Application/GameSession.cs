using System.Diagnostics;

using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Coordinates engine operations and publishes application notifications for a game session.
/// </summary>
public sealed class GameSession : IGameSession
{
    private bool _isDisposed;

    private readonly Activity? _sessionActivity;
    private readonly ActivityContext _activityContext;

    private readonly IGame _game;
    private readonly IGameContextAccessor<IRestorationContext> _restorationContextAccessor;
    private readonly IApplicationDispatcher<IGameApplicationEvent> _dispatcher;

    /// <inheritdoc/>
    public GameId GameId => _game.Id;

    /// <inheritdoc/>
    public GameTypeId GameTypeId => _game.TypeId;

    /// <inheritdoc/>
    public IReadOnlyGameState State => _game.State;

    /// <inheritdoc/>
    public GameVersion Version => _game.Version;

    /// <summary>
    /// Initializes a new <see cref="GameSession"/> instance.
    /// </summary>
    /// <param name="game">
    /// The game instance associated with the operation.
    /// </param>
    /// <param name="restorationContextAccessor">
    /// The accessor used to load the restoration context for the game.
    /// </param>
    /// <param name="dispatcher">
    /// The dispatcher used to publish application notifications.
    /// </param>
    public GameSession(
        IGame game,
        IGameContextAccessor<IRestorationContext> restorationContextAccessor,
        IApplicationDispatcher<IGameApplicationEvent> dispatcher)
    {
        ArgumentNullException.ThrowIfNull(game);
        _game = game;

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
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        token.ThrowIfCancellationRequested();

        using var _ = Telemetry.StartGameActivity(_game.Id, _activityContext);

        var engineResult = _game.Start();

        await (engineResult switch
        {
            ExecutedResult executed =>
                _dispatcher.PublishAsync(
                    new GameRunningEvent(_game.Id, executed.Batch),
                    token),

            PreparedResult prepared =>
                _dispatcher.PublishAsync(
                    new GamePreparedEvent(_game.Id, prepared.GameVersion),
                    token),

            _ => throw new InvalidOperationException(
                $"Engine result type {engineResult.GetType().Name} can't be handled.")
        });
    }

    /// <inheritdoc/>
    public async Task ExecuteAsync(ICommand command, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        ArgumentNullException.ThrowIfNull(command);

        token.ThrowIfCancellationRequested();

        using var _ = Telemetry.StartCommandActivity(command, _activityContext);

        var engineResult = _game.Execute(command);

        await (engineResult switch
        {
            RejectedResult rejected =>
                _dispatcher.PublishAsync(
                    new GameCommandDeclinedEvent(
                        _game.Id,
                        rejected.GameVersion,
                        command),
                    token),

            ExecutedResult executed =>
                _dispatcher.PublishAsync(
                    new NewGameEventsBatchCreatedEvent(_game.Id, executed.Batch),
                    token),

            PreparedResult prepared =>
                _dispatcher.PublishAsync(
                    new GameCommandPreparedEvent(
                        _game.Id,
                        prepared.GameVersion,
                        command),
                    token),

            _ => throw new InvalidOperationException(
                $"Engine result type {engineResult.GetType().Name} can't be handled.")
        });
    }

    /// <inheritdoc/>
    public async Task RestoreAsync(CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        token.ThrowIfCancellationRequested();

        var context = await _restorationContextAccessor.GetContextAsync(GameId, token);

        var version = Version;
        var batches = context.Batches
            .SkipWhile(batch => batch.GameVersion <= version)
            .ToList();

        if (batches.Count == 0)
        {
            return;
        }

        if (version == GameVersion.Default && batches[0].FirstOrDefault() is not GameStartedEvent)
        {
            throw new InvalidOperationException($"Game {GameId.Value} history must begin with a start event.");
        }

        foreach (var batch in batches)
        {
            _game.Apply(batch);
        }

        await _dispatcher.PublishAsync(
            new GameRestoredEvent(_game.Id, _game.Version),
            token);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _sessionActivity?.Dispose();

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

        _isDisposed = true;

        return ValueTask.CompletedTask;
    }
}
