namespace Centuriin.CardGame.Core.Engine.Models.Commands;

/// <summary>
/// Defines command reasons shared by all games.
/// </summary>
/// <remarks>
/// Published codes are stable. Games can declare their own codes from 1000 onward.
/// </remarks>
[ReasonRange(0, 999)]
public abstract class CommandReason
{
    /// <summary>
    /// The command was not rejected.
    /// </summary>
    public const int NONE = 0;

    /// <summary>
    /// The unexpected exception.
    /// </summary>
    public const int EXCEPTION = 1;

    /// <summary>
    /// The match has not started yet.
    /// </summary>
    public const int MATCH_NOT_STARTED = 2;

    /// <summary>
    /// The match has finished.
    /// </summary>
    public const int MATCH_FINISHED = 3;

    /// <summary>
    /// The match was aborted.
    /// </summary>
    public const int MATCH_ABORTED = 4;

    /// <summary>
    /// The actor was not found among the players.
    /// </summary>
    public const int UNKNOWN_ACTOR = 5;

    /// <summary>
    /// The actor is not the active player.
    /// </summary>
    public const int NOT_ACTIVE_PLAYER = 6;
}
