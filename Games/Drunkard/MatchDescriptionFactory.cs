using Centuriin.CardGame.Core.Application.Models.Modulation;
using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Drunkard;

/// <summary>
/// Validates the settings and participant count for Drunkard.
/// </summary>
internal sealed class MatchDescriptionFactory : MatchDescriptionFactoryBase
{
    private const int REQUIRED_PARTICIPANT_COUNT = 2;

    /// <inheritdoc/>
    protected override void ValidateMatch(
        IGameSettings settings,
        IReadOnlyList<PlayerId> players)
    {
        if (settings is not GameSettings)
        {
            throw new ArgumentException(
                "Drunkard match settings are required.",
                nameof(settings));
        }

        if (players.Count != REQUIRED_PARTICIPANT_COUNT)
        {
            throw new ArgumentException(
                $"Drunkard requires exactly {REQUIRED_PARTICIPANT_COUNT} participants.",
                nameof(players));
        }
    }
}
