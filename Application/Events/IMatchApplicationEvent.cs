using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Identifies the match and version associated with an application notification.
/// </summary>
public interface IMatchApplicationEvent
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the associated match version.
    /// </summary>
    public MatchVersion MatchVersion { get; }
}