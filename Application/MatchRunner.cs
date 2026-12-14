using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Creates, restores, and caches match sessions, then starts them only when their status is
/// <see cref="MatchStatus.Created"/>.
/// </summary>
public sealed class MatchRunner : IMatchRunner
{
    private readonly IMatchSessionsCache _sessionsCache;
    private readonly IMatchSessionFactory _sessionFactory;

    /// <summary>
    /// Initializes a new <see cref="MatchRunner"/> instance.
    /// </summary>
    /// <param name="sessionsCache">
    /// The cache containing active match sessions.
    /// </param>
    /// <param name="sessionFactory">
    /// The factory used to create match sessions.
    /// </param>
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
            await session.RestoreAsync(token);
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
