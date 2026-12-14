namespace Centuriin.CardGame.Core.Engine.Models;

/// <summary>
/// Identifies a match instance.
/// </summary>
/// <param name="Value">
/// The underlying unique identifier.
/// </param>
public readonly record struct MatchId(Guid Value);