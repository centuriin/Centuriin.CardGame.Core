using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Identifies the match and version associated with an application notification.
/// </summary>
public interface IMatchApplicationEvent
{
    /// <summary>
    /// Gets the identifier of the associated match.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the match version associated with this value.
    /// </summary>
    public MatchVersion MatchVersion { get; }
}