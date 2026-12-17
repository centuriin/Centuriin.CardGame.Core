using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates and runs match sessions.
/// </summary>
public interface IMatchRunner
{
    /// <summary>
    /// Synchronizes and caches a new session, then starts the match if it is created.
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
    /// A session already exists for the match, or synchronization or startup
    /// rejected the match history or state.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IMatchSession> RunGameAsync(
        MatchDescription description,
        CancellationToken token);
}