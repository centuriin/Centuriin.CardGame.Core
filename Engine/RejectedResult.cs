using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Indicates that command validation failed without advancing the match version.
/// </summary>
/// <param name="MatchVersion">
/// The version associated with the match operation.
/// </param>
public sealed record class RejectedResult(MatchVersion MatchVersion) : IEngineResult;