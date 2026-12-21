using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class MatchesRepository : IMatchesRepository
{
    private readonly ConcurrentDictionary<MatchId, MatchVersion> _versions = [];
    private readonly ConcurrentDictionary<MatchId, MatchStatus> _statuses = [];

    /// <inheritdoc/>
    public Task<MatchStatus?> FindStatusAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return Task.FromResult<MatchStatus?>(
            _statuses.TryGetValue(matchId, out var status) ? status : null);
    }

    /// <inheritdoc/>
    public Task UpdateVersionAsync(
        MatchId matchId,
        MatchVersion newVersion,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        _versions[matchId] = newVersion;

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task UpdateStatusAsync(
        MatchId matchId,
        MatchStatus newStatus,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        _statuses[matchId] = newStatus;

        return Task.CompletedTask;
    }
}
