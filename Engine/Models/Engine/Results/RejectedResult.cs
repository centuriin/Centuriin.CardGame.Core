namespace Centuriin.CardGame.Core.Engine.Models.Engine.Results;

/// <summary>
/// Reports a command rejection at the unchanged match version.
/// </summary>
public sealed record class RejectedResult : IEngineResult
{
    /// <inheritdoc/>
    public MatchVersion MatchVersion { get; }

    /// <summary>
    /// Gets the positive reason code for the rejection.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Creates a rejection at the specified version.
    /// </summary>
    /// <param name="matchVersion">The operation's match version.</param>
    /// <param name="statusCode">The positive reason code.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="statusCode"/> is zero or negative.
    /// </exception>
    public RejectedResult(MatchVersion matchVersion, int statusCode)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(statusCode);

        MatchVersion = matchVersion;
        StatusCode = statusCode;
    }
}
