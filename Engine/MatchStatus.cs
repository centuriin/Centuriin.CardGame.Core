namespace Centuriin.CardGame.Core.Engine;

/// <summary>
/// Describes the lifecycle status of a match.
/// </summary>
public enum MatchStatus
{
    /// <summary>
    /// No value has been selected.
    /// </summary>
    None,

    /// <summary>
    /// The match has been created but has not started.
    /// </summary>
    Created,

    /// <summary>
    /// The match is in progress.
    /// </summary>
    Running,

    /// <summary>
    /// The match has completed.
    /// </summary>
    Finished,

    /// <summary>
    /// The match has been stopped before completion.
    /// </summary>
    Aborted
}
