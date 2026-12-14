using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Exposes the match version associated with an engine operation.
/// </summary>
public interface IEngineResult
{
    /// <summary>
    /// Gets the associated match version.
    /// </summary>
    public MatchVersion MatchVersion { get; }
}
