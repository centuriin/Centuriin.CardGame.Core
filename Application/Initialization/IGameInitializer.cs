using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

namespace Centuriin.CardGame.Core.Application.Initialization;

/// <summary>
/// Describes game initializer for game initialization before starting.
/// </summary>
public interface IGameInitializer
{
    /// <summary>
    /// Populates the initial entity context for a game.
    /// </summary>
    /// <param name="description">
    /// The game description containing players, type, and settings.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The initialized state of the new game.
    /// </returns>
    public Task<IInitialStateContext> InitializeAsync(
        GameDescription description,
        CancellationToken token);
}
