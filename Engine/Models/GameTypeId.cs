namespace Centuriin.CardGame.Core.Engine.Models;

/// <summary>
/// Identifies a registered kind of match.
/// </summary>
/// <param name="Value">
/// The underlying identifier value.
/// </param>
public readonly record struct GameTypeId(int Value);