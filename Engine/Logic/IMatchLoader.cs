using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic;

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
    /// The cancellation token.
    /// </param>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task LoadAsync(IMatch match, CancellationToken token);
}