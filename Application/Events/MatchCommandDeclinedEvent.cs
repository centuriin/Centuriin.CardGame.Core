using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Reports that a command was rejected without advancing the match version.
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
    /// Initializes a new <see cref="MatchCommandDeclinedEvent"/> instance.
    /// </summary>
    /// <param name="matchId">
    /// The identifier of the match.
    /// </param>
    /// <param name="gameVersion">
    /// The version associated with the match operation.
    /// </param>
    /// <param name="command">
    /// The command to validate or execute.
    /// </param>
    public MatchCommandDeclinedEvent(
        MatchId matchId,
        MatchVersion gameVersion,
        ICommand command)
    {
        MatchId = matchId;
        MatchVersion = gameVersion;

        ArgumentNullException.ThrowIfNull(command);
        Command = command;
    }
}