using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Reports the outcome of processing a match command.
/// </summary>
/// <param name="Status">
/// The command outcome.
/// </param>
/// <param name="Version">
/// The applied batch version on execution or the version at validation otherwise.
/// </param>
public sealed record CommandResult(CommandStatus Status, MatchVersion Version);
