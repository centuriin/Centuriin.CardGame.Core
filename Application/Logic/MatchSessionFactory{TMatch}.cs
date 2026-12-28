using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Logic.Observability.Logging;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Application.Logic;

using IMatchLoadingContextAccessor = IMatchContextAccessor<MatchLoadingContextRequest, MatchLoadingContext>;
using IMatchRestorationContextAccessor = IMatchContextAccessor<MatchRestorationContextRequest, MatchRestorationContext>;

/// <summary>
/// Creates and loads sessions for one match implementation.
/// </summary>
/// <typeparam name="TMatch">
/// The match implementation created for each session.
/// </typeparam>
public sealed class MatchSessionFactory<TMatch> : IMatchSessionFactory
    where TMatch : IMatch
{
    private readonly IMatchFactory _matchFactory;
    private readonly IEnumerable<IMatchLoader> _loaders;
    private readonly IMatchLoadingContextAccessor _loadingContextAccessor;
    private readonly IMatchRestorationContextAccessor _restorationContextAccessor;
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;
    private readonly ICoreLogger<OwnedMatchSession> _logger;

    /// <summary>
    /// Creates a <see cref="MatchSessionFactory{TMatch}"/>.
    /// </summary>
    /// <param name="gameFactory">
    /// The factory used to create match instances.
    /// </param>
    /// <param name="loaders">
    /// The loaders applied to each created match.
    /// </param>
    /// <param name="loadingContextAccessor">
    /// The accessor for the profile and snapshot used by the loaders.
    /// </param>
    /// <param name="restorationContextAccessor">
    /// The restoration context accessor for new sessions.
    /// </param>
    /// <param name="dispatcher">
    /// The notification dispatcher for new sessions.
    /// </param>
    /// <param name="logger">
    /// The diagnostic logger for new sessions.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="gameFactory"/>, <paramref name="loaders"/>,
    /// <paramref name="loadingContextAccessor"/>, <paramref name="restorationContextAccessor"/>,
    /// <paramref name="dispatcher"/>, or <paramref name="logger"/> is <see langword="null"/>.
    /// </exception>
    public MatchSessionFactory(
        IMatchFactory gameFactory,
        IEnumerable<IMatchLoader> loaders,
        IMatchLoadingContextAccessor loadingContextAccessor,
        IMatchRestorationContextAccessor restorationContextAccessor,
        IApplicationDispatcher<IMatchApplicationEvent> dispatcher,
        ICoreLogger<OwnedMatchSession> logger)
    {
        ArgumentNullException.ThrowIfNull(gameFactory);
        _matchFactory = gameFactory;

        ArgumentNullException.ThrowIfNull(loaders);
        _loaders = loaders;

        ArgumentNullException.ThrowIfNull(loadingContextAccessor);
        _loadingContextAccessor = loadingContextAccessor;

        ArgumentNullException.ThrowIfNull(restorationContextAccessor);
        _restorationContextAccessor = restorationContextAccessor;

        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;

        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<IOwnedMatchSession> CreateAsync(
        MatchId matchId,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        var match = _matchFactory.Create<TMatch>(matchId);

        var context = 
            await _loadingContextAccessor.GetContextAsync(new(match.Id), token);

        foreach (var loader in _loaders)
        {
            loader.Load(match, context);
        }

        var session = new OwnedMatchSession(
            new MatchSession(
                match,
                _restorationContextAccessor,
                _dispatcher),
            _dispatcher,
            _logger);

        try
        {
            await session.SynchronizeAsync(token);

            return session;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }
}
