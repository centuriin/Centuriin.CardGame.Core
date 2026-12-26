namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// Identifies an individual match session.
/// </summary>
/// <param name="Value">
/// The underlying unique identifier.
/// </param>
public readonly record struct MatchSessionId(Guid Value);
