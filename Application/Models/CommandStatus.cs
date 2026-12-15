namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Identifies the outcome of processing a match command.
/// </summary>
public enum CommandStatus
{
    /// <summary>
    /// The host applied the command's event batch.
    /// </summary>
    Executed,

    /// <summary>
    /// A validation rule rejected the command.
    /// </summary>
    Rejected,

    /// <summary>
    /// The replica validated the command locally. The host's decision is unknown.
    /// </summary>
    Prepared
}
