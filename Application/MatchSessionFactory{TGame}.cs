using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Loading;
using Centuriin.CardGame.Core.Engine.Root;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Creates match sessions for a specific match type.
/// </summary>
/// <typeparam name="TMatch">
/// The match implementation created for each session.
/// </typeparam>
public sealed class MatchSessionFactory<TMatch> : IMatchSessionFactory
    where TMatch : IMatch
{
    private readonly IMatchFactory _gameFactory;
    private readonly IEnumerable<IMatchLoader> _loaders;
    private readonly IMatchContextAccessor<IRestorationContext> _contextAccessor;
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;

    /// <summary>
    /// Initializes a new <see cref="MatchSessionFactory{TGame}"/> instance.
    /// </summary>
    /// <param name="gameFactory">
    /// The factory used to create match instances.
    /// </param>
    /// <param name="loaders">
    /// The loaders applied to each created match.
    /// </param>
    /// <param name="contextAccessor">
    /// The accessor used by created sessions to load their restoration context.
    /// </param>
    /// <param name="_dispatcher">
    /// The dispatcher used by created sessions to publish application notifications.
    /// </param>
    public MatchSessionFactory(
        IMatchFactory gameFactory,
        IEnumerable<IMatchLoader> loaders,
        IMatchContextAccessor<IRestorationContext> contextAccessor,
        IApplicationDispatcher<IMatchApplicationEvent> _dispatcher)
    {
        ArgumentNullException.ThrowIfNull(gameFactory);
        _gameFactory = gameFactory;

        ArgumentNullException.ThrowIfNull(loaders);
        _loaders = loaders;

        ArgumentNullException.ThrowIfNull(contextAccessor);
        _contextAccessor = contextAccessor;

        ArgumentNullException.ThrowIfNull(_dispatcher);
        this._dispatcher = _dispatcher;
    }

    /// <inheritdoc/>
    public async Task<IMatchSession> CreateAsync(
        MatchDescription description,
        CancellationToken token)
    {
        var match = _gameFactory.Create<TMatch>(
            description.MatchId,
            description.GameTypeId);

        foreach (var loader in _loaders)
        {
            await loader.LoadAsync(match, token);
        }

        return new MatchSession(match, _contextAccessor, _dispatcher);
    }
}
