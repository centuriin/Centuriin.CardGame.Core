using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Application.Logic.Context.Master;

/// <summary>
/// Reads recorded batches after the cached match session's version.
/// </summary>
/// <remarks>
/// Reads from the initial version if no session is cached.
/// </remarks>
public sealed class MasterMatchRestorationContextAccessor :
    IMatchContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>
{
    private readonly IMatchEventsRepository _eventsRepository;
    private readonly IMatchSessionsCache _sessionsCache;

    /// <summary>
    /// Creates a <see cref="MasterMatchRestorationContextAccessor"/>.
    /// </summary>
    /// <param name="eventsRepository">
    /// The repository that stores recorded match events.
    /// </param>
    /// <param name="sessionsCache">
    /// The cache used to look up the current session version.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="eventsRepository"/> or <paramref name="sessionsCache"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MasterMatchRestorationContextAccessor(
        IMatchEventsRepository eventsRepository,
        IMatchSessionsCache sessionsCache)
    {
        ArgumentNullException.ThrowIfNull(eventsRepository);
        _eventsRepository = eventsRepository;

        ArgumentNullException.ThrowIfNull(sessionsCache);
        _sessionsCache = sessionsCache;
    }

    /// <inheritdoc/>
    public async Task<MatchRestorationContext> GetContextAsync(
        MatchRestorationContextRequest request,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var session = await _sessionsCache.FindAsync(request.MatchId, token);
        var version = session?.Version ?? MatchVersion.Default;

        var batches = await _eventsRepository.ReadAfterAsync(request.MatchId, version, token);

        return new(request.MatchId, batches);
    }
}
