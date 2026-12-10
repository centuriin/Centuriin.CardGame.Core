namespace Centuriin.CardGame.Core.Engine.Root;

/// <summary>
/// Creates authoritative games and replicas from game-scoped dependencies.
/// </summary>
public interface IGameFactory
{
    public IGame Create<TGame>(GameId gameId, GameTypeId typeId)
        where TGame : IGame;
}
