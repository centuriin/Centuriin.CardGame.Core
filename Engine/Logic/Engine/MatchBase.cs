using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;
using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Logic.Engine;

/// <summary>
/// Validates match state, identifiers, and versions.
/// </summary>
public abstract class MatchBase : IMatch
{
    private const int VERSION_INCREMENT = 1;

    private readonly IMatchState _state;
    private readonly IMatchEventApplier _eventApplier;
    private readonly ICommandValidator _commandValidator;

    /// <inheritdoc/>
    public MatchId Id { get; }

    /// <inheritdoc/>
    public GameTypeId TypeId { get; }

    /// <inheritdoc/>
    public MatchVersion Version { get; protected set; } = MatchVersion.Default;

    /// <inheritdoc/>
    public IReadOnlyMatchState State => _state;

    /// <summary>
    /// Gets the allocator used to assign entity identifiers.
    /// </summary>
    protected IEntityIdProvider EntityIdProvider { get; }

    /// <summary>
    /// Creates a <see cref="MatchBase"/>.
    /// </summary>
    /// <param name="id">
    /// The match identifier.
    /// </param>
    /// <param name="gameTypeId">
    /// The identifier of the registered match type.
    /// </param>
    /// <param name="state">
    /// The mutable match state.
    /// </param>
    /// <param name="entityIds">
    /// The allocator for entities in this match.
    /// </param>
    /// <param name="eventApplier">
    /// The recorded-event applier.
    /// </param>
    /// <param name="commandValidator">
    /// The pre-execution command validator.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="state"/>, <paramref name="entityIds"/>,
    /// <paramref name="eventApplier"/>, or <paramref name="commandValidator"/> is
    /// <see langword="null"/>.
    /// </exception>
    protected MatchBase(
        MatchId id,
        GameTypeId gameTypeId,
        IMatchState state,
        IEntityIdProvider entityIds,
        IMatchEventApplier eventApplier,
        ICommandValidator commandValidator)
    {
        Id = id;
        TypeId = gameTypeId;

        ArgumentNullException.ThrowIfNull(state);
        _state = state;

        ArgumentNullException.ThrowIfNull(entityIds);
        EntityIdProvider = entityIds;

        ArgumentNullException.ThrowIfNull(commandValidator);
        _commandValidator = commandValidator;

        ArgumentNullException.ThrowIfNull(eventApplier);
        _eventApplier = eventApplier;
    }

    /// <inheritdoc/>
    public IMatchSnapshot GetSnapshot() =>
        new MatchSnapshot(
            Id,
            TypeId,
            State.Status,
            Version,
            EntityIdProvider.LastEntityId,
            State.TurnAutomat.Capture(),
            State.Entities);

    /// <inheritdoc/>
    public IEngineResult Start()
    {
        if (State.Status is not MatchStatus.Created)
        {
            throw new InvalidOperationException(
                $"Game status should be {MatchStatus.Created}," +
                $" but found {State.Status}.");
        }

        _state.ChangeStatus(MatchStatus.Running);

        return StartCore();
    }

    /// <inheritdoc/>
    public void Apply(BatchesCollection batches)
    {
        ArgumentNullException.ThrowIfNull(batches);

        if (batches.Count == 0)
        {
            return;
        }

        ValidateHistory(batches);

        if (State.Status is MatchStatus.Created
            && Version == MatchVersion.Default)
        {
            _state.ChangeStatus(MatchStatus.Running);
        }

        ThrowIfNotRunning();

        foreach (var batch in batches)
        {
            foreach (var @event in batch.Events)
            {
                _eventApplier.Apply(@event);
            }

            Version = batch.MatchVersion;
        }
    }

    /// <inheritdoc/>
    public void LoadSnapshot(IMatchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.MatchId != Id
            || snapshot.TypeId != TypeId
            || _state.Status != MatchStatus.Created
            || !_state.Entities.IsEmpty)
        {
            throw new InvalidOperationException(
                $"Snapshot cannot initialize match {Id.Value} of type {TypeId.Value}.");
        }

        var turns = snapshot.Turns;
        if (turns is null || turns.Cycle.IsDefault || turns.Queue.IsDefault)
        {
            throw new InvalidOperationException(
                $"Snapshot for match {Id.Value} has no turn order.");
        }

        _state.ChangeStatus(snapshot.GameStatus);
        _state.TurnAutomat.Restore(turns);
        _state.Entities.Add(snapshot.Entities.Select(entity => entity.Copy()));
        EntityIdProvider.SetInitialId(snapshot.LastEntityId);

        Version = snapshot.Version;
    }

    /// <inheritdoc/>
    public IEngineResult Execute(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.MatchId != Id)
        {
            throw new InvalidOperationException(
                $"Command match id {command.MatchId.Value} should be equal to" +
                $" current match id {Id.Value}");
        }

        if (State.Status is not MatchStatus.Running)
        {
            return new RejectedResult(
                Version,
                State.Status switch
                {
                    MatchStatus.Created => CommandReason.MATCH_NOT_STARTED,
                    MatchStatus.Finished => CommandReason.MATCH_FINISHED,
                    MatchStatus.Aborted => CommandReason.MATCH_ABORTED,
                    _ => throw new InvalidOperationException(
                        $"Invalid match status {State.Status}.")
                });
        }

        var validation = _commandValidator.Validate(command);

        return validation.IsValid
            ? ExecuteCore(command)
            : new RejectedResult(Version, validation.StatusCode);
    }

    /// <summary>
    /// Runs startup for the match's role.
    /// </summary>
    /// <returns>
    /// The startup outcome and match version.
    /// </returns>
    protected abstract IEngineResult StartCore();

    /// <summary>
    /// Processes a validated command for the match's role.
    /// </summary>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <returns>
    /// The command outcome and match version.
    /// </returns>
    protected abstract IEngineResult ExecuteCore(ICommand command);

    private void ValidateHistory(BatchesCollection batches)
    {
        var first = batches[0];

        if (first.MatchVersion.Value - Version.Value != VERSION_INCREMENT)
        {
            throw new InvalidOperationException(
                $"Batch version {first.MatchVersion.Value} must follow" +
                $" current version {Version.Value}.");
        }

        if (Version == MatchVersion.Default
            && first.Events.FirstOrDefault() is not MatchStartedEvent)
        {
            throw new InvalidOperationException(
                $"Match {Id.Value} history must begin with a start event.");
        }

        if (batches
                .SelectMany(x => x)
                .FirstOrDefault(x => x.MatchId != Id) is { } incorrect)
        {
            throw new InvalidOperationException(
                $"Batch contains an event for match {incorrect.MatchId.Value}" +
                $" and cannot be applied to match {Id.Value}.");
        }
    }

    private void ThrowIfNotRunning()
    {
        if (State.Status is not MatchStatus.Running)
        {
            throw new InvalidOperationException(
                $"Game status should be {MatchStatus.Running}," +
                $" but found {State.Status}.");
        }
    }
}
