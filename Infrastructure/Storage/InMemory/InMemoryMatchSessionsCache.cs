using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

/// <summary>
/// Stores match sessions in a concurrent in-memory dictionary.
/// </summary>
public sealed class InMemoryMatchSessionsCache : IMatchSessionsCache
{
    private readonly ConcurrentDictionary<MatchId, IMatchSession> _sessions = [];

    /// <inheritdoc/>
    public ValueTask AddAsync(IMatchSession session, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(session);

        token.ThrowIfCancellationRequested();

        var matchId = session.MatchId;

        if (!_sessions.TryAdd(matchId, session))
        {
            throw new InvalidOperationException(
                $"A session for match {matchId.Value} is already cached.");
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask<IMatchSession?> FindAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        _sessions.TryGetValue(matchId, out var session);

        return new(session);
    }

    /// <inheritdoc/>
    public ValueTask<IMatchSession?> RemoveAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        _sessions.TryRemove(matchId, out var session);

        return new(session);
    }

    /// <inheritdoc/>
    public ValueTask<IEnumerable<IMatchSession>> ClearAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var sessions = _sessions.Values.ToList();

        _sessions.Clear();

        return new(sessions);
    }
}
