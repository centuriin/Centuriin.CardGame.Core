using System.Collections.Concurrent;

using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Root.State;
using Centuriin.CardGame.Core.Infrastructure.Storage.Abstractions.Repositories;

namespace Centuriin.CardGame.Core.Infrastructure.Storage.InMemory;

internal sealed class GameRepository : IGameRepository
{
    private readonly ConcurrentDictionary<GameId, GameVersion> _versions = [];

    /// <inheritdoc/>
    public Task UpdateVersion(GameId gameId, GameVersion newVersion)
    {
        _versions[gameId] = newVersion;

        return Task.CompletedTask;
    }
}
