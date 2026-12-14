using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;

namespace Centuriin.CardGame.Core.Application.Initialization;

/// <summary>
/// Describes match initializer for match initialization before starting.
/// </summary>
public interface IMatchInitializer
{
    /// <summary>
    /// Populates the initial entity context for a match.
    /// </summary>
    /// <param name="description">
    /// The match description containing players, type, and settings.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The initialized state of the new match.
    /// </returns>
    public Task<IInitialStateContext> InitializeAsync(
        MatchDescription description,
        CancellationToken token);
}
