using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Commands.Rules;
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
        IMatchState state,
        IEntityIdProvider entityIds,
        IMatchEventApplier eventApplier,
        ICommandValidator commandValidator)
    {
        Id = id;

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
    public IEngineResult Start()
    {
        if (State.Status is not MatchStatus.Created)
        {
            throw new EngineException(
                $"Game status should be {MatchStatus.Created}," +
                $" but found {State.Status}.");
        }

        var result = StartCore();

        _state.ChangeStatus(MatchStatus.Running);

        return result;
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

        if (State.Status is not MatchStatus.Running)
        {
            throw new EngineException(
                $"Game status should be {MatchStatus.Running}," +
                $" but found {State.Status}.");
        }

        foreach (var batch in batches)
        {
            foreach (var @event in batch.Events)
            {
                try
                {
                    _eventApplier.Apply(@event);
                }
                catch (InvalidOperationException ex)
                {
                    throw new EngineException(
                        $"Could not replay event {@event.GetType().Name}.",
                        ex);
                }
            }

            Version = batch.MatchVersion;
        }
    }

    /// <inheritdoc/>
    public IEngineResult Execute(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.MatchId != Id)
        {
            throw new EngineException(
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
                    _ => throw new EngineException(
                        $"Invalid match status {State.Status}.")
                });
        }

        CommandValidationResult validation;

        try
        {
            validation = _commandValidator.Validate(command);
        }
        catch (InvalidOperationException ex)
        {
            throw new EngineException(
                $"Could not validate command {command.GetType().Name}.",
                ex);
        }

        return validation.IsValid
            ? ExecuteCore(command)
            : new RejectedResult(Version, validation.StatusCode);
    }

    /// <inheritdoc/>
    public void Abort() => _state.ChangeStatus(MatchStatus.Aborted);

    /// <inheritdoc/>
    public IMatchSnapshot GetSnapshot() =>
        new MatchSnapshot(
            Id,
            State.Status,
            Version,
            EntityIdProvider.LastEntityId,
            State.TurnAutomat.Capture(),
            State.Entities);

    /// <inheritdoc/>
    public void LoadSnapshot(IMatchSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.MatchId != Id
            || _state.Status != MatchStatus.Created
            || !_state.Entities.IsEmpty)
        {
            throw new EngineException(
                $"Snapshot cannot initialize match {Id.Value}.");
        }

        var turns = snapshot.Turns;
        if (turns is null || turns.Cycle.IsDefault || turns.Queue.IsDefault)
        {
            throw new EngineException(
                $"Snapshot for match {Id.Value} has no turn order.");
        }

        try
        {
            _state.ChangeStatus(snapshot.GameStatus);
            _state.TurnAutomat.Restore(turns);
            _state.Entities.Add(snapshot.Entities.Select(entity => entity.Copy()));
            EntityIdProvider.SetInitialId(snapshot.LastEntityId);
        }
        catch (InvalidOperationException ex)
        {
            throw new EngineException(
                $"Snapshot could not initialize match {Id.Value}.",
                ex);
        }

        Version = snapshot.Version;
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
            throw new EngineException(
                $"Batch version {first.MatchVersion.Value} must follow" +
                $" current version {Version.Value}.");
        }

        if (Version == MatchVersion.Default
            && first.Events.FirstOrDefault() is not MatchStartedEvent)
        {
            throw new EngineException(
                $"Match {Id.Value} history must begin with a start event.");
        }

        if (batches
                .SelectMany(x => x)
                .FirstOrDefault(x => x.MatchId != Id) is { } incorrect)
        {
            throw new EngineException(
                $"Batch contains an event for match {incorrect.MatchId.Value}" +
                $" and cannot be applied to match {Id.Value}.");
        }
    }
}
