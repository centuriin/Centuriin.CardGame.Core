using Centuriin.CardGame.Core.Engine.Logic.Commands;
using Centuriin.CardGame.Core.Engine.Logic.ECS.Factories;
using Centuriin.CardGame.Core.Engine.Logic.Events;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine.Results;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

namespace Centuriin.CardGame.Core.Engine.Logic.Engine;

/// <summary>
/// Validates commands for external execution and replays events.
/// </summary>
public sealed class ReplicaMatch : MatchBase
{
    /// <summary>
    /// Creates a <see cref="ReplicaMatch"/>.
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
    /// <param name="commandValidator">
    /// The pre-execution command validator.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="state"/>, <paramref name="entityIdProvider"/>,
    /// <paramref name="eventApplier"/>, or <paramref name="commandValidator"/> is
    /// <see langword="null"/>.
    /// </exception>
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
