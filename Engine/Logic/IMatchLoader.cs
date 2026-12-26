using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic;

/// <summary>
/// Loads one part of a match's configuration or state.
/// </summary>
public interface IMatchLoader
{
    /// <summary>
    /// Loads configuration or state for a match using the supplied context.
    /// </summary>
    /// <param name="match">
    /// The match.
    /// </param>
    /// <param name="context">
    /// The loading context for the match.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="match"/> or <paramref name="context"/> is <see langword="null"/>.
    /// </exception>
    public void Load(IMatch match, MatchLoadingContext context);
}
