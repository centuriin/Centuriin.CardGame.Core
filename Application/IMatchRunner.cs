using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Creates and runs match sessions.
/// </summary>
public interface IMatchRunner
{
    /// <summary>
    /// Creates, restores, and caches a session, starting it if still
    /// <see cref="MatchStatus.Created"/>.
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