namespace Centuriin.CardGame.Core.Application.Models;

/// <summary>
/// A match session whose owner releases its resources.
/// </summary>
public interface IOwnedMatchSession :
    IMatchSession,
    IDisposable,
    IAsyncDisposable
{
}
