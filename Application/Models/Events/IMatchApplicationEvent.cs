using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models.Events;

/// <summary>
/// Identifies the match and version of a notification.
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