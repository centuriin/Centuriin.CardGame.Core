using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class MatchRepository : IMatchRepository
{
    private readonly ConcurrentDictionary<MatchId, MatchVersion> _versions = [];

    /// <inheritdoc/>
    public Task UpdateVersion(MatchId matchId, MatchVersion newVersion)
    {
        _versions[matchId] = newVersion;

        return Task.CompletedTask;
    }
}
