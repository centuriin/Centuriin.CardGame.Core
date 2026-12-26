using Centuriin.CardGame.Core.Engine.Models.Context;
using Centuriin.CardGame.Core.Engine.Models.Engine;

namespace Centuriin.CardGame.Core.Engine.Logic;

/// <summary>
/// Initializes a match from its saved snapshot.
/// </summary>
public sealed class MatchSnapshotLoader : IMatchLoader
{
    /// <inheritdoc/>
    public void Load(IMatch match, MatchLoadingContext context)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(context);

        match.LoadSnapshot(context.Snapshot);
    }
}
