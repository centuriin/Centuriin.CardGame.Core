using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Factories;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Events.Domain;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Produces and applies events for startup and accepted commands.
/// </summary>
public sealed class MasterMatch : MatchBase
{
    private readonly IMatchEventProducer _eventProducer;

    /// <summary>
    /// Creates a <see cref="MasterMatch"/>.
    /// </summary>
    /// <param name="id">
    /// The match identifier.
    /// </param>
    /// <param name="typeId">
    /// The match type identifier.
    /// </param>
    /// <param name="state">
    /// The mutable match state.
    /// </param>
    /// <param name="entityIdProvider">
    /// The allocator used to assign entity identifiers.
    /// </param>
    /// <param name="eventApplier">
    /// The recorded-event applier.
    /// </param>
    /// <param name="eventProducer">
    /// The service that produces and applies successor events.
    /// </param>
    /// <param name="commandValidator">
    /// The pre-execution command validator.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="state"/>, <paramref name="entityIdProvider"/>,
    /// <paramref name="eventApplier"/>, <paramref name="eventProducer"/>, or
    /// <paramref name="commandValidator"/> is <see langword="null"/>.
    /// </exception>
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
