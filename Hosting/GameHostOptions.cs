using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Hosting;

internal sealed class GameHostOptions
{
    public bool IsMaster { get; set; }

    public IEnumerable<KeyValuePair<GameTypeId, IGameModule>> Modules { get; set; }

    public Func<IServiceCollection, IServiceCollection> UseStorage { get; set; }

#pragma warning disable CS8618 // Nullable will validate later.
    internal GameHostOptions() { }
#pragma warning restore CS8618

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
