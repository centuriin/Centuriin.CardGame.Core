namespace Centuriin.CardGame.Core.Engine.Models.Context.Requests;

/// <summary>
/// Match context request.
/// </summary>
/// <typeparam name="TContext">
/// Requested context type.
/// </typeparam>
public interface IMatchContextRequest<TContext>
    where TContext : IMatchContext
{
    /// <summary>
    /// Gets the match identifier.
    /// </summary>
    public MatchId MatchId { get; }
}