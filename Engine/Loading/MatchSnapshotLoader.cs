using Centuriin.CardGame.Core.Engine.Context;
using Centuriin.CardGame.Core.Engine.Root;

namespace Centuriin.CardGame.Core.Engine.Loading;

public sealed class MatchSnapshotLoader : IMatchLoader
{
    private readonly IMatchContextAccessor<IMatchSnapshotContext> _snapshotContextAccessor;

    public MatchSnapshotLoader(
        IMatchContextAccessor<IMatchSnapshotContext> snapshotContextAccessor)
    {
        ArgumentNullException.ThrowIfNull(snapshotContextAccessor);
        _snapshotContextAccessor = snapshotContextAccessor;
    }

    /// <inheritdoc/>
    public async Task LoadAsync(IMatch match, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(match);

        token.ThrowIfCancellationRequested();

        var context = await _snapshotContextAccessor.GetContextAsync(match.Id, token);

        match.LoadSnapshot(context.Snapshot);
    }
}
