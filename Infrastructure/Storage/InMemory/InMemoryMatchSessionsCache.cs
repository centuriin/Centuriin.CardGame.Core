using System.Collections.Concurrent;
using System.Collections.Immutable;

using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

/// <summary>
/// Stores active match sessions in memory.
/// </summary>
public sealed class InMemoryMatchSessionsCache : 
    IMatchSessionsCache,
    IAsyncDisposable
{
    private bool _disposed;

    private readonly ConcurrentDictionary<MatchSessionId, IMatchSession> _sessions = [];
    private readonly ConcurrentDictionary<MatchId, MatchSessionId> _matchSessionsMap = [];

    /// <inheritdoc/>
    public ValueTask AddAsync(IMatchSession session, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        ArgumentNullException.ThrowIfNull(session);

        token.ThrowIfCancellationRequested();

        _sessions[session.Id] = session;
        _matchSessionsMap[session.MatchId] = session.Id;

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask<IMatchSession?> FindMatchRelatedAsync(
        MatchId matchId, 
        CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!_matchSessionsMap.TryGetValue(matchId, out var sessionId))
        {
            return ValueTask.FromResult<IMatchSession?>(null);
        }

        _ = _sessions.TryGetValue(sessionId, out var session);

        return new(session);
    }

    /// <inheritdoc/>
    public ValueTask<IMatchSession?> FindAsync(MatchSessionId sessionId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        _ = _sessions.TryGetValue(sessionId, out var session);

        return new(session);
    }

    /// <inheritdoc/>
    public ValueTask<IMatchSession?> RemoveAsync(MatchSessionId sessionId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        _ = _sessions.TryRemove(sessionId, out var session);

        return new(session);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        var sessions = _sessions.ToImmutableDictionary(); 
        
        foreach (var session in sessions.Values)
        {
            await DisposeIfPossibleAsync(session);
        }

        _sessions.Clear();
        _matchSessionsMap.Clear();
    }

    private static async Task DisposeIfPossibleAsync(IMatchSession session)
    {
        if (session is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync();
        }
        else if (session is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
