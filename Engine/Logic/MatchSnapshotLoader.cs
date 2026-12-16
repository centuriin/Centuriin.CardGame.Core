using Centuriin.CardGame.Core.Engine.Logic.Context;
using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Context.Requests;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic;

using IMatchSnapshotAccessor = IMatchContextAccessor<MatchSnapshotContextRequest, MatchSnapshotContext>;

/// <summary>
/// Initializes a match from its saved snapshot.
/// </summary>
public sealed class MatchSnapshotLoader : IMatchLoader
{
    private readonly IMatchSnapshotAccessor _snapshotContextAccessor;

    /// <summary>
    /// Creates a <see cref="MatchSnapshotLoader"/>.
    /// </summary>
    /// <param name="snapshotContextAccessor">
    /// The snapshot accessor.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshotContextAccessor"/> is <see langword="null"/>.
    /// </exception>
    public MatchSnapshotLoader(IMatchSnapshotAccessor snapshotContextAccessor)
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

        var context = await _snapshotContextAccessor.GetContextAsync(
            new(match.Id), 
            token);

        match.LoadSnapshot(context.Snapshot);
    }
}
