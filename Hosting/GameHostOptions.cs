using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Hosting;

/// <summary>
/// Holds the host configuration before service registration.
/// </summary>
internal sealed class GameHostOptions
{
    /// <summary>
    /// Gets or sets whether the host runs authoritative matches.
    /// </summary>
    public bool IsMaster { get; set; }

    /// <summary>
    /// Gets or sets the game modules registered by match type.
    /// </summary>
    public IEnumerable<KeyValuePair<GameTypeId, IGameModule>> Modules { get; set; }

    /// <summary>
    /// Gets or sets the callback that registers storage services.
    /// </summary>
    public Func<IServiceCollection, IServiceCollection> UseStorage { get; set; }

#pragma warning disable CS8618 // Nullable will validate later.
    internal GameHostOptions() { }
#pragma warning restore CS8618

    /// <summary>
    /// Checks for storage registration and at least one module.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if the host has the required configuration.
    /// Otherwise, <see langword="false"/>.
    /// </returns>
    public bool IsValid()
    {
        if (Modules is null || !Modules.Any())
        {
            return false;
        }

        if (UseStorage is null)
        {
            return false;
        }

        return true;
    }
}
