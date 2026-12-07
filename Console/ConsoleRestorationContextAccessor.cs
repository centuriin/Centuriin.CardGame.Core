using Centuriin.CardGame.Core.Engine;
using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Events.Domain;

namespace Centuriin.CardGame.Core.Console;

internal sealed class ConsoleRestorationContextAccessor : IGameContextAccessor<IRestorationContext>
{
    private IRestorationContext? _next;

    public void SetBatch(GameId gameId, IGameEventsBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);

        _next = new RestorationContext(gameId, batch);
    }

    public Task<IRestorationContext> GetContextAsync(GameId gameId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (_next is not { } context || context.GameId != gameId)
        {
            throw new InvalidOperationException($"No restoration batch for game {gameId.Value}.");
        }

        _next = null;

        return Task.FromResult(context);
    }

    private sealed record RestorationContext(GameId GameId, IGameEventsBatch RestorationBatch) : IRestorationContext;
}
