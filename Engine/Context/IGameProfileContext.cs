using Centuriin.CardGame.Core.Engine.Loading.Configuration;

namespace Centuriin.CardGame.Core.Engine.Context;

/// <summary>
/// Provides the configuration profile selected for a match.
/// </summary>
public interface IGameProfileContext : IMatchContext
{
    /// <summary>
    /// Gets the configuration profile selected for the match.
    /// </summary>
    public IGameProfile Profile { get; }
}