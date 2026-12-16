using System.ComponentModel;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;

namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Reports the outcome of processing a match command.
/// </summary>
public sealed record CommandResult
{
    /// <summary>
    /// Gets the command outcome.
    /// </summary>
    public CommandStatus Status { get; }

    /// <summary>
    /// Gets the applied batch version on execution or the unchanged version otherwise.
    /// </summary>
    public MatchVersion Version { get; init; }

    /// <summary>
    /// Gets the rejection reason, or <see cref="CommandReason.NONE"/> on success.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Creates a result with the command outcome and match version.
    /// </summary>
    /// <param name="status">
    /// The command outcome.
    /// </param>
    /// <param name="version">
    /// The version associated with the outcome.
    /// </param>
    /// <param name="statusCode">
    /// A positive code for rejection, or <see cref="CommandReason.NONE"/> otherwise.
    /// </param>
    /// <exception cref="InvalidEnumArgumentException">
    /// <paramref name="status"/> is not a defined <see cref="CommandStatus"/> value.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="status"/> is <see cref="CommandStatus.None"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="statusCode"/> is not positive for a rejected command
    /// or is nonzero for an executed or prepared command.
    /// </exception>
    public CommandResult(
        CommandStatus status,
        MatchVersion version,
        int statusCode = CommandReason.NONE)
    {
        if (!Enum.IsDefined(status))
        {
            throw new InvalidEnumArgumentException(
                nameof(status),
                (int)status,
                typeof(CommandStatus));
        }

        ValidateStatusAndCode(status, statusCode);

        Status = status;
        Version = version;
        StatusCode = statusCode;
    }

    private static void ValidateStatusAndCode(CommandStatus status, int statusCode)
    {
        if (status is CommandStatus.None)
        {
            throw new ArgumentException(
                $"{CommandStatus.None} not supported.",
                nameof(status));
        }

        if (status is CommandStatus.Rejected)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(statusCode);
        }
        else if (status is CommandStatus.Executed or CommandStatus.Prepared)
        {
            ArgumentOutOfRangeException.ThrowIfNotEqual(statusCode, CommandReason.NONE);
        }
    }
}
