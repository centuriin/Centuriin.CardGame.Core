using Centuriin.CardGame.Core.Application.Events;
using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Loading;
using Centuriin.CardGame.Core.Engine.Root;

namespace Centuriin.CardGame.Core.Application;

/// <summary>
/// Creates game sessions for a specific game type.
/// </summary>
/// <typeparam name="TGame">
/// The game implementation created for each session.
/// </typeparam>
public sealed class GameSessionFactory<TGame> : IGameSessionFactory
    where TGame : IGame
{
    private readonly IGameFactory _gameFactory;
    private readonly IEnumerable<IGameLoader> _loaders;
    private readonly IGameContextAccessor<IRestorationContext> _contextAccessor;
    private readonly IApplicationDispatcher<IGameApplicationEvent> _dispatcher;

    /// <summary>
    /// Initializes a new <see cref="GameSessionFactory{TGame}"/> instance.
    /// </summary>
    /// <param name="gameFactory">
    /// The factory used to create game instances.
    /// </param>
    /// <param name="loaders">
    /// The loaders applied to each created game.
    /// </param>
    /// <param name="contextAccessor">
    /// The accessor used by created sessions to load their restoration context.
    /// </param>
    /// <param name="_dispatcher">
    /// The dispatcher used by created sessions to publish application notifications.
    /// </param>
    public GameSessionFactory(
        IGameFactory gameFactory,
        IEnumerable<IGameLoader> loaders,
        IGameContextAccessor<IRestorationContext> contextAccessor,
        IApplicationDispatcher<IGameApplicationEvent> _dispatcher)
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
    public async Task<IGameSession> CreateAsync(
        GameDescription description,
        CancellationToken token)
    {
        var game = _gameFactory.Create<TGame>(
            description.GameId,
            description.GameTypeId);

        foreach (var loader in _loaders)
        {
            await loader.LoadAsync(game, token);
        }

        return new GameSession(game, _contextAccessor, _dispatcher);
    }
}
