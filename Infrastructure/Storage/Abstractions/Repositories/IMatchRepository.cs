using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Updates stored match version metadata.
/// </summary>
public interface IMatchRepository
{
    /// <summary>
    /// Updates the stored version of a match.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="newVersion">
    /// The match version to store.
    /// </param>
    /// <returns>
    /// A task that completes when the operation finishes.
    /// </returns>
    public Task UpdateVersion(MatchId matchId, MatchVersion newVersion);
}
