using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.ECS.Templates;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

/// <summary>
/// Stores and retrieves player decks by match type.
/// </summary>
public interface IDecksRepository
{
    /// <summary>
    /// Stores a player deck for a match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="playerId">
    /// The external player identifier.
    /// </param>
    /// <param name="templates">
    /// The card templates in the deck.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="templates"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task AddDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        IEnumerable<CardTemplate> templates,
        CancellationToken token);

    /// <summary>
    /// Gets a player's card templates for a match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="playerId">
    /// The external player identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The card templates in the player's deck.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// No deck is stored for the specified player and match type.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<IReadOnlyCollection<CardTemplate>> GetDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        CancellationToken token);

    /// <summary>
    /// Checks for a player deck by match type.
    /// </summary>
    /// <param name="gameTypeId">
    /// The match type identifier.
    /// </param>
    /// <param name="playerId">
    /// The external player identifier.
    /// </param>
    /// <param name="token">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the deck is stored, otherwise
    /// <see langword="false"/>.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="token"/> requested cancellation.
    /// </exception>
    public Task<bool> HasDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        CancellationToken token);
}