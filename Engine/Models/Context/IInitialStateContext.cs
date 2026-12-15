using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Engine.Models.Context;

/// <summary>
/// Provides mutable entities during match initialization.
/// </summary>
public interface IInitialStateContext : IReadOnlyInitialStateContext
{
    /// <inheritdoc cref="IReadOnlyInitialStateContext.Entities"/>
    /// <remarks>
    /// Allows entity and component edits.
    /// </remarks>
    public new IEntitiesCollection Entities { get; }

    /// <inheritdoc/>
    IReadOnlyEntitiesCollection IReadOnlyInitialStateContext.Entities => Entities;
}
