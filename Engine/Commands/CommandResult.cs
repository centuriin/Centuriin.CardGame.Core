using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Engine.Commands;

/// <summary>
/// Describes command success and the associated match version.
/// </summary>
/// <param name="IsSuccess">
/// Whether the command succeeded.
/// </param>
/// <param name="Version">
/// The match version associated with the command result.
/// </param>
public sealed record CommandResult(bool IsSuccess, MatchVersion Version);
