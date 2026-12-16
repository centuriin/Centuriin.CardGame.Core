using Centuriin.CardGame.Core.Engine.Models.Commands;

namespace Centuriin.CardGame.Core.Drunkard.Commands;

/// <summary>
/// Defines command reasons specific to Drunkard.
/// </summary>
public abstract class DrunkardReason : CommandReason
{
    /// <summary>
    /// The player has no playable card in their hand.
    /// </summary>
    public const int EMPTY_HAND = 1000;
}
