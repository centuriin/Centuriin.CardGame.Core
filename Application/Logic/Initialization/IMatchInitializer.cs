using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic.Initialization;

/// <summary>
/// Creates the initial entity state of a match.
/// </summary>
public interface IMatchInitializer
{
    /// <summary>
    /// Populates the initial entity context for a match.
    /// </summary>
    /// <param name="description">
    /// The match description, including players, type, and settings.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The initialized state of the new match.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="description"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IInitialStateContext> InitializeAsync(
        MatchDescription description,
        CancellationToken token);
}
