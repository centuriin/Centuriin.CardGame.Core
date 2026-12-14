using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic.Engine;

/// <summary>
/// Creates authoritative matches and replicas from match-scoped dependencies.
/// </summary>
public interface IMatchFactory
{
    /// <summary>
    /// Creates a match of the requested implementation.
    /// </summary>
    /// <typeparam name="TMatch">
    /// The concrete match implementation to create.
    /// </typeparam>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="typeId">
    /// The match type identifier.
    /// </param>
    /// <returns>
    /// The new match instance.
    /// </returns>
    public IMatch Create<TMatch>(MatchId matchId, GameTypeId typeId)
        where TMatch : IMatch;
}
