using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;

namespace Centuriin.CardGame.Core.Application.Logic;

/// <inheritdoc/>
public sealed class MatchRunner : IMatchRunner
{
    private readonly IMatchSessionsCache _sessionsCache;
    private readonly IMatchSessionFactory _sessionFactory;

    /// <summary>
    /// Creates a <see cref="MatchRunner"/>.
    /// </summary>
    /// <param name="sessionsCache">
    /// The cache containing active match sessions.
    /// </param>
    /// <param name="sessionFactory">
    /// The factory used to create match sessions.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="sessionsCache"/> or <paramref name="sessionFactory"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MatchRunner(
        IMatchSessionsCache sessionsCache,
        IMatchSessionFactory sessionFactory)
    {
        ArgumentNullException.ThrowIfNull(sessionsCache);
        _sessionsCache = sessionsCache;

        ArgumentNullException.ThrowIfNull(sessionFactory);
        _sessionFactory = sessionFactory;
    }

    /// <inheritdoc/>
    public async Task<IMatchSession> RunGameAsync(
        MatchDescription description,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(description);

        token.ThrowIfCancellationRequested();

        if (await _sessionsCache.FindAsync(description.MatchId, token) is { })
        {
            throw new InvalidOperationException(
                $"Game session {description.MatchId.Value} already exists.");
        }

        var session = await _sessionFactory.CreateAsync(description, token);

        try
        {
            await session.SynchronizeAsync(token);
            await _sessionsCache.AddAsync(session, token);
        }
        catch
        {
            await session.DisposeAsync();

            throw;
        }

        try
        {
            if (session.State.Status is MatchStatus.Created)
            {
                await session.StartAsync(token);
            }

            return session;
        }
        catch
        {
            await _sessionsCache.RemoveByGameIdAsync(session.MatchId, CancellationToken.None);

            throw;
        }
    }
}
