using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Retrieves card templates for a player's deck in a match type.
/// </summary>
public interface IDecksRepository
{
    public Task AddDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        IEnumerable<CardTemplate> templates,
        CancellationToken token);

    /// <summary>
    /// Retrieves the card templates for the specified player's deck and match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The identifier of the match type.
    /// </param>
    /// <param name="playerId">
    /// The external player identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token for the operation.
    /// </param>
    /// <returns>
    /// The requested entity templates.
    /// </returns>
    public Task<IReadOnlyCollection<CardTemplate>> GetDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        CancellationToken token);

    public Task<bool> HasDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        CancellationToken token);
}