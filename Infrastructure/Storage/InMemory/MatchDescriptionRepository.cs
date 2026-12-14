using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class MatchDescriptionRepository : IMatchDescriptionRepository
{
    private readonly ConcurrentDictionary<MatchId, MatchDescription> _descriptions = [];

    /// <inheritdoc/>
    public Task<MatchDescription?> FindAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return Task.FromResult(_descriptions.GetValueOrDefault(matchId));
    }

    /// <inheritdoc/>
    public Task AddAsync(MatchDescription gameDescription, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(gameDescription);

        token.ThrowIfCancellationRequested();

        _descriptions[gameDescription.MatchId] = gameDescription;

        return Task.CompletedTask;
    }
}
