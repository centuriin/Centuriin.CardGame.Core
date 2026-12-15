using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.ECS.Entities;

namespace Centuriin.CardGame.Core.Application.Models.Modulation.Initialization;

/// <summary>
/// Creates entities from the match description and existing entities.
/// </summary>
public interface IEntityInitializer
{
    /// <summary>
    /// Creates the entities contributed by this initialization step.
    /// </summary>
    /// <param name="description">
    /// The match description containing the type, settings, and players.
    /// </param>
    /// <param name="context">
    /// The initial state populated by preceding initializers.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The contributed entities.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="description"/> or <paramref name="context"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IReadOnlyCollection<EntityBase>> InitializeAsync(
        MatchDescription description,
        IReadOnlyInitialStateContext context,
        CancellationToken token);
}
