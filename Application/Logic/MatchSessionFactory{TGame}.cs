using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Application.Models.Events;
using Centuriin.CardGame.Core.Engine.Logic;
using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Logic.Engine;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Application.Logic;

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
    private readonly IMatchFactory _gameFactory;
    private readonly IEnumerable<IMatchLoader> _loaders;
    private readonly IMatchRestorationContextAccessor _contextAccessor;
    private readonly IApplicationDispatcher<IMatchApplicationEvent> _dispatcher;

    /// <summary>
    /// Creates a <see cref="MatchSessionFactory{TMatch}"/>.
    /// </summary>
    /// <param name="gameFactory">
    /// The factory used to create match instances.
    /// </param>
    /// <param name="loaders">
    /// The loaders applied to each created match.
    /// </param>
    /// <param name="contextAccessor">
    /// The restoration context accessor for new sessions.
    /// </param>
    /// <param name="_dispatcher">
    /// The notification dispatcher for new sessions.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="gameFactory"/>, <paramref name="loaders"/>,
    /// <paramref name="contextAccessor"/>, or <paramref name="_dispatcher"/> is
    /// <see langword="null"/>.
    /// </exception>
    public MatchSessionFactory(
        IMatchFactory gameFactory,
        IEnumerable<IMatchLoader> loaders,
        IMatchRestorationContextAccessor contextAccessor,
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
