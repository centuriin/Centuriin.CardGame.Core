using Centuriin.CardGame.Core.Engine.Models.Engine;
using Centuriin.CardGame.Core.Engine.Models.Profiles;

namespace Centuriin.CardGame.Core.Engine.Models.Context;

/// <summary>
/// Provides the configuration profile and snapshot used to load a match.
/// </summary>
public sealed class MatchLoadingContext : MatchContextBase
{
    /// <summary>
    /// Gets the configuration profile selected for the match.
    /// </summary>
    public IGameProfile Profile { get; }

    /// <summary>
    /// Gets the state of the match at the captured version.
    /// </summary>
    public IMatchSnapshot Snapshot { get; }

    /// <summary>
    /// Creates a loading context for the match identified by the snapshot.
    /// </summary>
    /// <param name="profile">
    /// The configuration profile selected for the match.
    /// </param>
    /// <param name="snapshot">
    /// The snapshot to load.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="profile"/> or <paramref name="snapshot"/> is <see langword="null"/>.
    /// </exception>
    public MatchLoadingContext(IGameProfile profile, IMatchSnapshot snapshot)
        : base(snapshot?.MatchId ?? throw new ArgumentNullException(nameof(snapshot)))
    {
        ArgumentNullException.ThrowIfNull(profile);
        Profile = profile;
        Snapshot = snapshot;
    }
}
