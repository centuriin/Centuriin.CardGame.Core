using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Commands;
using Centuriin.CardGame.Core.Engine.Root.State;

namespace Centuriin.CardGame.Core.Application.Events;

/// <summary>
/// Reports that a replica validated a command for external execution.
/// </summary>
public sealed class MatchCommandPreparedEvent : IMatchApplicationEvent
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
    /// Creates a <see cref="MatchCommandPreparedEvent"/>.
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
    /// <exception cref="ArgumentNullException">
    /// <paramref name="command"/> is <see langword="null"/>.
    /// </exception>
    public MatchCommandPreparedEvent(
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
