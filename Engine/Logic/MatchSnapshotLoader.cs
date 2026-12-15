using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic;

/// <summary>
/// Initializes a match from its saved snapshot.
/// </summary>
public sealed class MatchSnapshotLoader : IMatchLoader
{
    private readonly IMatchContextAccessor<IMatchSnapshotContext> _snapshotContextAccessor;

    /// <summary>
    /// Creates a <see cref="MatchSnapshotLoader"/>.
    /// </summary>
    /// <param name="snapshotContextAccessor">
    /// The snapshot accessor.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshotContextAccessor"/> is <see langword="null"/>.
    /// </exception>
    public MatchSnapshotLoader(
        IMatchContextAccessor<IMatchSnapshotContext> snapshotContextAccessor)
    {
        ArgumentNullException.ThrowIfNull(snapshotContextAccessor);
        _snapshotContextAccessor = snapshotContextAccessor;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="match"/> is <see langword="null"/>.
    /// </exception>
    public async Task LoadAsync(IMatch match, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(match);

        token.ThrowIfCancellationRequested();

        var context = await _snapshotContextAccessor.GetContextAsync(match.Id, token);

        match.LoadSnapshot(context.Snapshot);
    }
}
