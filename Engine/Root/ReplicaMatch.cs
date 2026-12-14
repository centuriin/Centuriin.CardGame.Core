using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.ECS.Entities.Factories;
using Centuriin.CardGame.Core.Engine.Events;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Validates commands for external execution and applies authoritative event batches.
/// </summary>
public sealed class ReplicaMatch : MatchBase
{
    /// <summary>
    /// Initializes a new <see cref="ReplicaMatch"/> instance.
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
    /// <param name="commandValidator">
    /// The validator used to check commands before execution.
    /// </param>
    public ReplicaMatch(
        MatchId id,
        GameTypeId typeId,
        IMatchState state,
        IEntityIdProvider entityIdProvider,
        IMatchEventApplier eventApplier,
        ICommandValidator commandValidator)
        : base(id, typeId, state, entityIdProvider, eventApplier, commandValidator)
    {
    }

    /// <inheritdoc/>
    protected override PreparedResult StartCore()
        => new(Version);

    /// <inheritdoc/>
    protected override PreparedResult ExecuteCore(ICommand command)
        => new(Version);
}
