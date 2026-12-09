using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Factories;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Validates lifecycle, identifiers, and versions before delegating game operations.
/// </summary>
public abstract class GameBase : IGame
{
    private const int VERSION_INCREMENT = 1;

    private readonly IGameState _state;
    private readonly IGameEventApplier _eventApplier;
    private readonly ICommandValidator _commandValidator;

    /// <inheritdoc/>
    public GameId Id { get; }

    /// <inheritdoc/>
    public GameTypeId GameTypeId { get; }

    /// <inheritdoc/>
    public GameVersion Version { get; protected set; } = GameVersion.Default;

    /// <inheritdoc/>
    public IReadOnlyGameState State => _state;

    /// <summary>
    /// Gets the allocator for entities in this game.
    /// </summary>
    protected IEntityIdProvider EntityIds { get; }

    /// <summary>
    /// Initializes a new <see cref="GameBase"/> instance.
    /// </summary>
    /// <param name="id">
    /// The game identifier.
    /// </param>
    /// <param name="gameTypeId">
    /// The identifier of the registered game type.
    /// </param>
    /// <param name="state">
    /// The mutable game state.
    /// </param>
    /// <param name="entityIds">
    /// The allocator for entities in this game.
    /// </param>
    /// <param name="eventApplier">
    /// The service used to apply recorded events.
    /// </param>
    /// <param name="commandValidator">
    /// The validator used to check commands before execution.
    /// </param>
    protected GameBase(
        GameId id,
        GameTypeId gameTypeId,
        IGameState state,
        IEntityIdProvider entityIds,
        IGameEventApplier eventApplier,
        ICommandValidator commandValidator)
    {
        Id = id;
        GameTypeId = gameTypeId;

        ArgumentNullException.ThrowIfNull(state);
        _state = state;

        ArgumentNullException.ThrowIfNull(entityIds);
        EntityIds = entityIds;

        ArgumentNullException.ThrowIfNull(commandValidator);
        _commandValidator = commandValidator;

        ArgumentNullException.ThrowIfNull(eventApplier);
        _eventApplier = eventApplier;
    }

    /// <inheritdoc/>
    public IGameSnapshot GetSnapshot() => 
        new GameSnapshot(
            Id,
            GameTypeId,
            State.Status,
            Version,
            EntityIds.LastEntityId,
            State.TurnAutomat.Capture(),
            State.Entities);

    /// <inheritdoc/>
    public IEngineResult Start()
    {
        if (State.Status is not GameStatus.Created)
        {
            throw new InvalidOperationException(
                $"Game status should be {GameStatus.Created}," +
                $" but found {State.Status}.");
        }

        _state.ChangeStatus(GameStatus.Running);

        return StartCore();
    }

    /// <inheritdoc/>
    public void Apply(IGameEventsBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);

        if (batch.Events.FirstOrDefault(x => x.GameId != Id) is { } incorrect)
        {
            throw new InvalidOperationException(
                $"Batch contains incorrect related game id event {incorrect.GameId}" +
                $" and is not applicable to current game id {Id.Value}");
        }

        if (batch.GameVersion.Value - Version.Value != VERSION_INCREMENT)
        {
            throw new InvalidOperationException(
                $"Batch version {batch.GameVersion.Value} should be greater than" +
                $" current version {Version.Value}");
        }

        if (State.Status is GameStatus.Created
            && Version == GameVersion.Default
            && batch.Events.FirstOrDefault() is GameStartedEvent started)
        {
            _state.ChangeStatus(GameStatus.Running);
        }

        ThrowIfNotRunning();

        foreach (var @event in batch)
        {
            _eventApplier.Apply(@event);
        }

        Version = batch.GameVersion;
    }

    /// <inheritdoc/>
    public IEngineResult Execute(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.GameId != Id)
        {
            throw new InvalidOperationException(
                $"Command game id {command.GameId.Value} should be equal to" +
                $" current game id {Id.Value}");
        }

        ThrowIfNotRunning();

        if (!_commandValidator.IsValid(command))
        {
            return new RejectedResult(Version);
        }

        return ExecuteCore(command);
    }

    /// <summary>
    /// Performs the startup operation specific to the authoritative game or replica.
    /// </summary>
    /// <returns>
    /// The execution, preparation, or rejection result and its game version.
    /// </returns>
    protected abstract IEngineResult StartCore();

    /// <summary>
    /// Performs command processing specific to the authoritative game or replica.
    /// </summary>
    /// <param name="command">
    /// The command to validate or execute.
    /// </param>
    /// <returns>
    /// The execution, preparation, or rejection result and its game version.
    /// </returns>
    protected abstract IEngineResult ExecuteCore(ICommand command);

    /// <summary>
    /// Initializes game state and the entity allocator from a snapshot.
    /// </summary>
    protected void LoadSnapshot(IGameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.GameId != Id
            || snapshot.TypeId != GameTypeId
            || _state.Status != GameStatus.Created 
            || !_state.Entities.IsEmpty)
        {
            throw new InvalidOperationException(
                $"Snapshot cannot initialize game {Id.Value} of type {GameTypeId.Value}.");
        }

        var turns = snapshot.Turns;
        if (turns is null || turns.Cycle.IsDefault || turns.Queue.IsDefault)
        {
            throw new InvalidOperationException(
                $"Snapshot for game {Id.Value} has no turn order.");
        }

        _state.ChangeStatus(snapshot.GameStatus);
        _state.TurnAutomat.Restore(turns);
        _state.Entities.Add(snapshot.Entities.Select(entity => entity.Copy()));
        EntityIds.SetInitialId(snapshot.LastEntityId);

        Version = snapshot.Version;
    }

    private void ThrowIfNotRunning()
    {
        if (State.Status is not GameStatus.Running)
        {
            throw new InvalidOperationException(
                $"Game status should be {GameStatus.Running}," +
                $" but found {State.Status}.");
        }
    }
}
