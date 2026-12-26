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
    /// <remarks>
    /// Replaces any entry with the same session identifier and updates the lookup
    /// for the match. Entries with other session identifiers remain cached.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">
    /// The cache has been disposed.
    /// </exception>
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
    /// <remarks>
    /// This lookup ignores the cancellation token.
    /// </remarks>
    /// <exception cref="ObjectDisposedException">
    /// The cache has been disposed.
    /// </exception>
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
    /// <exception cref="ObjectDisposedException">
    /// The cache has been disposed.
    /// </exception>
    public ValueTask<IMatchSession?> FindAsync(MatchSessionId sessionId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        _ = _sessions.TryGetValue(sessionId, out var session);

        return new(session);
    }

    /// <inheritdoc/>
    /// <exception cref="ObjectDisposedException">
    /// The cache has been disposed.
    /// </exception>
    public ValueTask<IMatchSession?> RemoveAsync(MatchSessionId sessionId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        _ = _sessions.TryRemove(sessionId, out var session);

        if (session is not null)
        {
            _ = _matchSessionsMap.TryRemove(
                new KeyValuePair<MatchId, MatchSessionId>(session.MatchId, session.Id));
        }

        return new(session);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Disposes the cached sessions that support disposal and clears the cache.
    /// </remarks>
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
