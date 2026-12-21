using Centuriin.CardGame.Core.Engine.Models.Events;

namespace Centuriin.CardGame.Core.Engine.Models.Commands;

/// <summary>
/// Describes a player's intended action and its initial match event.
/// </summary>
public interface ICommand
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }

    /// <summary>
    /// Gets the player who issued the command.
    /// </summary>
    public PlayerId Actor { get; }

    /// <summary>
    /// Creates the initial domain event used to process this command.
    /// </summary>
    /// <returns>
    /// The initial domain event for this command.
    /// </returns>
    public IMatchEvent YieldMatchEvent();
}
