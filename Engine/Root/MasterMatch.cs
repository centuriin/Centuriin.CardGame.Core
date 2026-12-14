using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Factories;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Produces and applies authoritative event batches for startup and accepted commands.
/// </summary>
public sealed class MasterMatch : MatchBase
{
    private readonly IMatchEventProducer _eventProducer;

    /// <summary>
    /// Initializes a new <see cref="MasterMatch"/> instance.
    /// </summary>
    /// <param name="id">
    /// The match identifier.
    /// </param>
    /// <param name="typeId">
    /// The match type id.
    /// </param>
    /// <param name="state">
    /// The mutable match state.
    /// </param>
    /// <param name="entityIdProvider">
    /// The entity id provider.
    /// </param>
    /// <param name="eventApplier">
    /// The service used to apply recorded events.
    /// </param>
    /// <param name="eventProducer">
    /// The service used to produce and apply successor events.
    /// </param>
    /// <param name="commandValidator">
    /// The validator used to check commands before execution.
    /// </param>
    public MasterMatch(
        MatchId id,
        GameTypeId typeId,
        IMatchState state,
        IEntityIdProvider entityIdProvider,
        IMatchEventApplier eventApplier,
        IMatchEventProducer eventProducer,
        ICommandValidator commandValidator)
        : base(id, typeId, state, entityIdProvider, eventApplier, commandValidator)
    {
        ArgumentNullException.ThrowIfNull(eventProducer);
        _eventProducer = eventProducer;
    }

    /// <inheritdoc/>
    protected override ExecutedResult StartCore()
    {
        var batch = new MatchEventsBatch(
            ++Version,
            _eventProducer.Produce(new MatchStartedEvent(Id)));

        return new(batch);
    }

    /// <inheritdoc/>
    protected override ExecutedResult ExecuteCore(ICommand command)
    {
        var @event = command.YieldGameEvent();

        var batch = new MatchEventsBatch(
            ++Version,
            _eventProducer.Produce(@event));

        return new(batch);
    }
}
