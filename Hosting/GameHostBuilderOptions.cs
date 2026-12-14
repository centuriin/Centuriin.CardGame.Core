using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Hosting;

internal sealed class GameHostBuilderOptions
{
    public bool IsMaster { get; set; }

    public IEnumerable<KeyValuePair<GameTypeId, IGameModule>> Modules { get; set; }

    public Func<IServiceCollection, IServiceCollection> UseStorage { get; set; }

#pragma warning disable CS8618 // Nullable will validate later.
    internal GameHostBuilderOptions() { }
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
