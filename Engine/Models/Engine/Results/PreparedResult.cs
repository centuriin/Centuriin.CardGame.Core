namespace Centuriin.CardGame.Core.Engine.Models.Engine.Results;

/// <summary>
/// Reports that a replica operation is ready for authoritative execution.
/// </summary>
/// <param name="MatchVersion">
/// The operation's match version.
/// </param>
public sealed record class PreparedResult(MatchVersion MatchVersion) : IEngineResult;