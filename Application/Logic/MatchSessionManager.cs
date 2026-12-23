using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <inheritdoc cref="IMatchSessionManager"/>
public sealed class MatchSessionManager : IMatchSessionManager, IAsyncDisposable
{
    private bool _disposed;

    private readonly IMatchSessionFactory _factory;
    private readonly IMatchSessionsCache _cache;

    /// <summary>
    /// Creates a manager that owns its active match sessions.
    /// </summary>
    /// <param name="factory">
    /// The factory that creates match sessions.
    /// </param>
    /// <param name="cache">
    /// The cache for this manager's active sessions.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="factory"/> or <paramref name="cache"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MatchSessionManager(IMatchSessionFactory factory, IMatchSessionsCache cache)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;

        ArgumentNullException.ThrowIfNull(cache);
        _cache = cache;
    }

    /// <inheritdoc/>
    public async Task<IMatchSession> OpenAsync(MatchId matchId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        if (await _cache.FindAsync(matchId, token) is { })
        {
            throw new InvalidOperationException(
                $"Session {matchId.Value} is already open.");
        }

        var session = await _factory.CreateAsync(matchId, token);

        try
        {
            await _cache.AddAsync(session, token);

            return session;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task CloseAsync(MatchId matchId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        var session = await _cache.RemoveAsync(matchId, token)
            ?? throw new InvalidOperationException(
                $"Session {matchId.Value} is not open.");

        await DisposeIfPossibleAsync(session);
    }

    /// <inheritdoc/>
    public ValueTask<IMatchSession?> FindAsync(MatchId matchId, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        token.ThrowIfCancellationRequested();

        return _cache.FindAsync(matchId, token);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        var sessions = await _cache.ClearAsync(CancellationToken.None);

        foreach (var session in sessions)
        {
            await DisposeIfPossibleAsync(session);
        }

        _disposed = true;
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
