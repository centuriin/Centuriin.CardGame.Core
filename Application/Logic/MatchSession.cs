using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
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
    private readonly IMatch _match;
    private readonly IMatchRestorationContextAccessor _restorationContextAccessor;
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;
    private readonly ICoreLogger<MatchSession> _logger;

    /// <inheritdoc/>
    public MatchId MatchId => _match.Id;

    /// <inheritdoc/>
    public MatchSessionId Id { get; } = new(Guid.CreateVersion7());

    /// <inheritdoc/>
    public IReadOnlyMatchState State => _match.State;

    /// <inheritdoc/>
    public MatchVersion Version => _match.Version;

    /// <inheritdoc/>
    public bool IsFailed { get; private set; }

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
    /// <param name="logger">
    /// Logger.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="match"/>, <paramref name="restorationContextAccessor"/>,
    /// <paramref name="dispatcher"/> or <paramref name="logger"/>
    /// is <see langword="null"/>.
    /// </exception>
    public MatchSession(
        IMatch match,
        IMatchRestorationContextAccessor restorationContextAccessor,
        IApplicationDispatcher<IMatchApplicationEvent> dispatcher,
        ICoreLogger<MatchSession> logger)
    {
        ArgumentNullException.ThrowIfNull(match);
        _match = match;

        ArgumentNullException.ThrowIfNull(restorationContextAccessor);
        _restorationContextAccessor = restorationContextAccessor;

        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;

        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        ThrowIfFailed();

        try
        {
            if (_match.State.Status is not MatchStatus.Created)
            {
                return;
            }

            var engineResult = _match.Start();

            switch (engineResult)
            {
                case ExecutedResult executed:
                    await _dispatcher.PublishAsync(
                        new MatchRunningEvent(_match.Id, executed.Batch),
                        token);
                    break;

                case PreparedResult prepared:
                    await _dispatcher.PublishAsync(
                        new MatchPreparedEvent(_match.Id, prepared.MatchVersion),
                        token);

                    break;

                default:
                    throw new InvalidOperationException(
                        $"Engine result type {engineResult.GetType().Name}" +
                        " can't be handled.");
            }
        }
        catch (EngineException ex)
        {
            await ProduceEngineFailedEventAsync(ex, token);
        }
        
    }

    /// <inheritdoc/>
    public async Task<CommandResult> ExecuteAsync(
        ICommand command,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(command);

        token.ThrowIfCancellationRequested();

        ThrowIfFailed();

        try
        {
            var engineResult = _match.Execute(command);

            switch (engineResult)
            {
                case ExecutedResult executed:
                    await _dispatcher.PublishAsync(
                        new NewMatchEventsBatchCreatedEvent(_match.Id, executed.Batch),
                        token);

                    return new(CommandStatus.Executed, executed.MatchVersion);

                case RejectedResult rejected:
                    await _dispatcher.PublishAsync(
                        new MatchCommandDeclinedEvent(
                            _match.Id,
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
                            _match.Id,
                            prepared.MatchVersion,
                            command),
                        token);

                    return new(CommandStatus.Prepared, prepared.MatchVersion);

                default:
                    throw new InvalidOperationException(
                        $"Engine result type {engineResult.GetType().Name}" +
                        " can't be handled.");
            }
        }
        catch (EngineException ex)
        {
            await ProduceEngineFailedEventAsync(ex, token);

            return new(CommandStatus.Rejected, Version, CommandReason.EXCEPTION);
        }
    }

    /// <inheritdoc/>
    public async Task SynchronizeAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        ThrowIfFailed();

        try
        {
            var context = await _restorationContextAccessor.GetContextAsync(
                new(MatchId, Version),
                token);

            if (context.Batches.Count == 0)
            {
                return;
            }

            _match.Apply(context.Batches);

            await _dispatcher.PublishAsync(
                new MatchRestoredEvent(_match.Id, _match.Version),
                token);
        }
        catch (EngineException ex)
        {
            await ProduceEngineFailedEventAsync(ex, token);
        }

    }

    private void ThrowIfFailed()
    {
        if (IsFailed)
        {
            throw new InvalidOperationException(
                "Session was failed and can't be used more.");
        }
    }

    private async Task ProduceEngineFailedEventAsync(
        EngineException exception,
        CancellationToken token)
    {
        IsFailed = true;

        _logger.LogError(exception, "Engine error was throwing.");

        await _dispatcher.PublishAsync(
            new MatchEngineFailedEvent(MatchId, Version, Id, exception),
            token);
    }
}
