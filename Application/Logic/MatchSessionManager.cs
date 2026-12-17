using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

namespace Centuriin.CardGame.Core.Application.Logic;

public sealed class MatchSessionManager :
    IMatchSessionManager,
    IAsyncDisposable
{
    private bool _disposed;

    private readonly IMatchSessionFactory _factory;
    private readonly IMatchSessionsCache _cache;

    public MatchSessionManager(
        IMatchSessionFactory factory,
        IMatchSessionsCache cache)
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
                $"Session {matchId.Value} already exists and opened.");
        }

        var session = await _factory.CreateAsync(matchId, token);

        try
        {
            await _cache.AddAsync(session, token);

            await session.SynchronizeAsync(token);

            if (session.State.Status is MatchStatus.Created)
            {
                await session.StartAsync(token);
            }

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
                $"Session {matchId.Value} does not exists.");

        await session.DisposeAsync();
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
            await session.DisposeAsync();
        }

        _disposed = true;
    }
}
