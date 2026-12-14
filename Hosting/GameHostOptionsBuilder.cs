using Centuriin.CardGame.Core.Application.Modulation;
using Centuriin.CardGame.Core.Engine;

namespace Centuriin.CardGame.Core.Hosting;

public sealed class GameHostOptionsBuilder
{
    private GameHostOptions _options = new();

    internal GameHostOptionsBuilder() { }

    public GameHostOptionsBuilder UseStorage(
        Func<IServiceCollection, IServiceCollection> useDelegate)
    {
        ArgumentNullException.ThrowIfNull(useDelegate);
        _options.UseStorage = useDelegate;

        return this;
    }

    public GameHostOptionsBuilder SetIsMaster(bool isMaster)
    {
        _options.IsMaster = isMaster;
        return this;
    }

    public GameHostOptionsBuilder SetModules(
        IEnumerable<KeyValuePair<GameTypeId, IGameModule>> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        _options.Modules = modules;

        return this;
    }

    internal GameHostOptions Build()
    {
        var result = _options;

        if (!result.IsValid())
        {
            throw new InvalidOperationException("Invalid options.");
        }

        _options = new GameHostOptions();

        return result;
    }
}
