using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Indicates that command validation failed without advancing the match version.
/// </summary>
/// <param name="MatchVersion">
/// The operation's match version.
/// </param>
public sealed record class RejectedResult(MatchVersion MatchVersion) : IEngineResult;