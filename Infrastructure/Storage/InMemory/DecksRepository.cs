using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.ECS.Templates;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class DecksRepository : IDecksRepository
{
    private readonly ConcurrentDictionary<(GameTypeId, PlayerId), List<CardTemplate>> _decks = [];

    /// <inheritdoc/>
    public Task AddDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        IEnumerable<CardTemplate> templates,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(templates);

        token.ThrowIfCancellationRequested();

        _decks[(gameTypeId, playerId)] = [.. templates];

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<IReadOnlyCollection<CardTemplate>> GetDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (!_decks.TryGetValue((gameTypeId, playerId), out var deck))
        {
            throw new InvalidOperationException(
                $"Deck for match type {gameTypeId.Value}" +
                $" and player id {playerId.Value} not found.");
        }

        return Task.FromResult<IReadOnlyCollection<CardTemplate>>(deck);
    }

    /// <inheritdoc/>
    public Task<bool> HasDeckAsync(
        GameTypeId gameTypeId,
        PlayerId playerId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return Task.FromResult(_decks.ContainsKey((gameTypeId, playerId)));
    }
}
