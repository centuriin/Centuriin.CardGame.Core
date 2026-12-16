namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Identifies the outcome of processing a match command.
/// </summary>
public enum CommandStatus
{
    /// <summary>
    /// None.
    /// </summary>
    None,

    /// <summary>
    /// The host applied the command's event batch.
    /// </summary>
    Executed,

    /// <summary>
    /// The match status or a validation rule caused a command rejection.
    /// </summary>
    Rejected,

    /// <summary>
    /// The replica validated the command locally. The host's decision is unknown.
    /// </summary>
    Prepared
}
