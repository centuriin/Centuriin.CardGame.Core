using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;

namespace Centuriin.CardGame.Core.Application.Models.Events;

/// <summary>
/// Reports a command rejection at the unchanged match version.
/// </summary>
public sealed record class MatchCommandDeclinedEvent : IMatchApplicationEvent
{
    /// <inheritdoc/>
    public MatchId MatchId { get; }

    /// <inheritdoc/>
    public MatchVersion MatchVersion { get; }

    /// <summary>
    /// Gets the command associated with the notification.
    /// </summary>
    public ICommand Command { get; }

    /// <summary>
    /// Gets the positive reason code for the rejection.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Creates a <see cref="MatchCommandDeclinedEvent"/>.
    /// </summary>
    /// <param name="matchId">
    /// The match identifier.
    /// </param>
    /// <param name="gameVersion">
    /// The operation's match version.
    /// </param>
    /// <param name="command">
    /// The command to process.
    /// </param>
    /// <param name="statusCode">The positive reason code.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="statusCode"/> is zero or negative.
    /// </exception>
    public MatchCommandDeclinedEvent(
        MatchId matchId,
        MatchVersion gameVersion,
        ICommand command,
        int statusCode)
    {
        MatchId = matchId;
        MatchVersion = gameVersion;

        ArgumentNullException.ThrowIfNull(command);
        Command = command;

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(statusCode);
        StatusCode = statusCode;
    }
}
