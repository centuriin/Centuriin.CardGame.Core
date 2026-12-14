namespace Centuriin.CardGame.Core.Engine.Models.Engine.Results;

/// <summary>
/// Reports validation failure at the unchanged match version.
/// </summary>
/// <param name="MatchVersion">
/// The operation's match version.
/// </param>
public sealed record class RejectedResult(MatchVersion MatchVersion) : IEngineResult;