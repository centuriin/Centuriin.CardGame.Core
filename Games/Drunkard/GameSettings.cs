using System.ComponentModel;

using Centuriin.CardGame.Core.Engine.Models;

namespace Centuriin.CardGame.Core.Drunkard;

/// <summary>
/// Stores the deck selection for a Drunkard match.
/// </summary>
public sealed class GameSettings : IGameSettings
{
    /// <summary>
    /// Gets the selected standard deck size.
    /// </summary>
    public DeckType DeckType { get; }

    /// <summary>
    /// Creates a <see cref="GameSettings"/>.
    /// </summary>
    /// <param name="deckType">
    /// The standard deck size to use.
    /// </param>
    /// <exception cref="InvalidEnumArgumentException">
    /// <paramref name="deckType"/> is not a supported deck type.
    /// </exception>
    public GameSettings(DeckType deckType)
    {
        if (!Enum.IsDefined(deckType) || deckType == default)
        {
            throw new InvalidEnumArgumentException(
                nameof(deckType),
                (int)deckType,
                typeof(DeckType));
        }
        DeckType = deckType;
    }

    /// <inheritdoc/>
    public bool Equals(IGameSettings? other) =>
        other is GameSettings settings
        && DeckType == settings.DeckType;
}
