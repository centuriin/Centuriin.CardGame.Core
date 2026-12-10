using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Root;

namespace Centuriin.CardGame.Core.Engine.Loading;

public sealed class GameSnapshotLoader : IGameLoader
{
    private readonly IGameContextAccessor<IGameSnapshotContext> _snapshotContextAccessor;

    public GameSnapshotLoader(
        IGameContextAccessor<IGameSnapshotContext> snapshotContextAccessor)
    {
        ArgumentNullException.ThrowIfNull(snapshotContextAccessor);
        _snapshotContextAccessor = snapshotContextAccessor;
    }

    /// <inheritdoc/>
    public async Task LoadAsync(IGame game, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(game);

        token.ThrowIfCancellationRequested();

        var context = await _snapshotContextAccessor.GetContextAsync(game.Id, token);

        game.LoadSnapshot(context.Snapshot);
    }
}
