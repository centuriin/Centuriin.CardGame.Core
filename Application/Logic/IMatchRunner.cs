using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates and runs match sessions.
/// </summary>
public interface IMatchRunner
{
    /// <summary>
    /// Restores and caches a new session, starting the match if needed.
    /// </summary>
    /// <param name="description">
    /// The match description.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The created match session.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="description"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A session already exists for the match.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IMatchSession> RunGameAsync(
        MatchDescription description,
        CancellationToken token);
}