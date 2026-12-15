using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <summary>
/// Creates match sessions and their match-scoped dependencies.
/// </summary>
public interface IMatchSessionFactory
{
    /// <summary>
    /// Creates and loads a match session without starting it.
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
    public Task<IMatchSession> CreateAsync(
        MatchDescription description,
        CancellationToken token);
}