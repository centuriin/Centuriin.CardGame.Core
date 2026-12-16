namespace Centuriin.CardGame.Core.Engine.Models.Commands.Rules;

/// <summary>
/// Reports whether a command passed validation or was rejected with a reason code.
/// </summary>
public readonly record struct CommandValidationResult
{
    /// <summary>
    /// Gets the successful validation result, equivalent to the default value.
    /// </summary>
    public static CommandValidationResult Passed => default;

    /// <summary>
    /// Gets the reason for rejection, or <see cref="CommandReason.NONE"/> on success.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Gets whether the command passed validation.
    /// </summary>
    public bool IsValid => StatusCode == CommandReason.NONE;

    private CommandValidationResult(int statusCode)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    /// Creates a rejection with the stated reason.
    /// </summary>
    /// <param name="statusCode">The positive reason code.</param>
    /// <returns>The rejected validation result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="statusCode"/> is zero or negative.
    /// </exception>
    public static CommandValidationResult Rejected(int statusCode)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(statusCode);

        return new(statusCode);
    }
}
