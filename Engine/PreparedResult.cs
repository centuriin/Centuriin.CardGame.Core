using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Reports that a replica operation is ready for authoritative execution.
/// </summary>
/// <param name="MatchVersion">
/// The operation's match version.
/// </param>
public sealed record class PreparedResult(MatchVersion MatchVersion) : IEngineResult;