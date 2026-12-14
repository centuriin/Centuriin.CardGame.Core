using Centuriin.CardGame.Core.Engine.Root;

namespace Centuriin.CardGame.Core.Engine.Loading;

/// <summary>
/// Loads one part of a match's configuration or initial state.
/// </summary>
public interface IMatchLoader
{
    /// <summary>
    /// Loads configuration or initial state for a match.
    /// </summary>
    /// <param name="match">
    /// The match.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    public Task LoadAsync(IMatch match, CancellationToken token);
}