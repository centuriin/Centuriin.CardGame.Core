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
    public async ValueTask AddAsync(IMatchSession session, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(session);

        token.ThrowIfCancellationRequested();

        _sessions[session.MatchId] = session;
    }

    /// <inheritdoc/>
    public async ValueTask<IMatchSession?> FindAsync(
        MatchId matchId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        return _sessions.TryGetValue(matchId, out var session)
            ? session
            : null;
    }

    /// <inheritdoc/>
    public async ValueTask RemoveByGameIdAsync(MatchId matchId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        _ = _sessions.Remove(matchId, out var session);

        if (session is not null)
        {
            await session.DisposeAsync();
        }
    }
}
